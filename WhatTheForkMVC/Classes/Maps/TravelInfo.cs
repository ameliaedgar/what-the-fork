using System;

namespace WhatTheForkMVC.Classes.Maps
{
    public class TravelInfo
    {
        private double miles = 0;
        private double minutes = 0;
        private bool hasRoute = false;

        public double Miles
        {
            get { return miles; }
            set { miles = value; }
        }

        public double Minutes
        {
            get { return minutes; }
            set { minutes = value; }
        }

        public bool HasRoute
        {
            get { return hasRoute; }
            set { hasRoute = value; }
        }
    }
}
