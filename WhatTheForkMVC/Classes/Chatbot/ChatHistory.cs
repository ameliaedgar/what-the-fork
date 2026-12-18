using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace WhatTheForkMVC.Classes
{
    public class ChatHistory
    {
        private const String SessionKey = "ChatHistory";
        private const int MaxMessages = 40;

        public static List<ChatMessage> Load(ISession session)
        {
            String json = session.GetString(SessionKey);
            if (json == null)
            {
                return new List<ChatMessage>();
            }
            return JsonSerializer.Deserialize<List<ChatMessage>>(json, AIJsonUtilities.DefaultOptions);
        }

        public static void Save(ISession session, List<ChatMessage> messages)
        {
            while (messages.Count > MaxMessages || (messages.Count > 0 && messages[0].Role != ChatRole.User))
            {
                messages.RemoveAt(0);
            }
            session.SetString(SessionKey, JsonSerializer.Serialize(messages, AIJsonUtilities.DefaultOptions));
        }

        public static void Clear(ISession session)
        {
            session.Remove(SessionKey);
        }

        public static bool IsBubble(ChatMessage message)
        {
            if (message.Role != ChatRole.User && message.Role != ChatRole.Assistant)
            {
                return false;
            }
            return message.Text != "";
        }

        public static String GetRoleName(ChatMessage message)
        {
            if (message.Role == ChatRole.User)
            {
                return "user";
            }
            return "assistant";
        }
    }
}