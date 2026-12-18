using Microsoft.AspNetCore.SignalR;
namespace WhatTheForkMVC.Hubs
{
    public class RestaurantHub:Hub
    {
        public static String GroupName(int restaurantId)
        {
            return $"restaurant-{restaurantId}";
        }
    }
}
