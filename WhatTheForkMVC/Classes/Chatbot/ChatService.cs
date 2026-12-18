using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WhatTheForkMVC.Views.Chatbot;
using WhatTheForkMVC.Classes.Chatbot;


namespace WhatTheForkMVC.Chatbot
{
    public class ChatService
    {
        private IChatClient chatClient;

        public ChatService(IChatClient theChatClient)
        {
            chatClient = theChatClient;
        }

        public ChatOptions BuildOptions(int userID, String firstName, String currentFilters)
        {
            RecommandationTools tools = new RecommandationTools(userID);

            ChatOptions options = new ChatOptions();
            options.Instructions = ChatPrompts.ChatInstructions.Build(firstName, currentFilters);

            options.Tools = new List<AITool>
            {
                AIFunctionFactory.Create(tools.GetUserReviews),
                AIFunctionFactory.Create(tools.GetUserSearchHistory),
                AIFunctionFactory.Create(tools.GetSearchOptions),
                AIFunctionFactory.Create(tools.SearchRestaurants)
            };
            return options;
        }

        public async Task<ChatResponse> GetReplyAsync(List<ChatMessage> messages, int userID, String firstName, String currentFilters)
        {
            return await chatClient.GetResponseAsync(messages, BuildOptions(userID, firstName, currentFilters));
        }
        public IAsyncEnumerable<ChatResponseUpdate> StreamReplyAsync(List<ChatMessage> messages, int userID, String firstName, String currentFilters)
        {
            return chatClient.GetStreamingResponseAsync(messages, BuildOptions(userID, firstName, currentFilters));
        }
    }
}