using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WhatTheForkMVC.Classes;
using WhatTheForkMVC.Classes.Login;
using WhatTheForkMVC.Chatbot;
using Microsoft.AspNetCore.SignalR;
using WhatTheForkMVC.Hubs;

namespace WhatTheForkMVC.Controllers
{
    public class ChatController : Controller
    {
        private ChatService chatService;

        private IHubContext<ChatHub> chatHub;
        private const int SteamDelayMS = 60;

        public ChatController(IChatClient chatClient, IHubContext<ChatHub> theChatHub)
        {
            chatService = new ChatService(chatClient);
            chatHub = theChatHub;
        }

        [HttpPost]
        public async Task<IActionResult> Send(String message, String filters, String connectionId)
        {
            if (!SessionUser.IsLoggedIn(HttpContext.Session))
            {
                return Json(new { reply = "Please log in to use the recommendation chat." });
            }
            if (String.IsNullOrWhiteSpace(message))
            {
                return Json(new { reply = "" });
            }

            if (String.IsNullOrEmpty(filters))
            {
                filters = "no search yet";
            }

            UserAccounts user = SessionUser.GetUser(HttpContext.Session);
            List<ChatMessage> messages = ChatHistory.Load(HttpContext.Session);
            messages.Add(new ChatMessage(ChatRole.User, message));

            ChatResponse response;
            try
            {
                if (String.IsNullOrEmpty(connectionId))
                {
                    response = await chatService.GetReplyAsync(messages, user.UserID, user.FirstName, filters);
                }
                else
                {
                    List<ChatResponseUpdate> updates = new List<ChatResponseUpdate>();
                    await foreach (ChatResponseUpdate update in chatService.StreamReplyAsync(messages, user.UserID, user.FirstName, filters))
                    {
                        updates.Add(update);
                        if (!String.IsNullOrEmpty(update.Text))
                        {
                            await chatHub.Clients.Client(connectionId).SendAsync("ReceivePiece", update.Text);
                            await Task.Delay(SteamDelayMS);
                        }
                    }
                    response = updates.ToChatResponse();
                }
            }
            catch (Exception)
            {
                return Json(new { reply = "Sorry, recommendations aren't available right now. Please try again in a minute." });
            }

            messages.AddRange(response.Messages);
            ChatHistory.Save(HttpContext.Session, messages);
            return Json(new { reply = response.Text });
        }

        [HttpPost]
        public IActionResult Clear()
        {
            ChatHistory.Clear(HttpContext.Session);
            return Json(new { cleared = true });
        }
    }
}