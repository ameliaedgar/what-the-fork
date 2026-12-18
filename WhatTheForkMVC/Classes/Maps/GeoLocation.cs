using System;

namespace WhatTheForkMVC.Classes.Maps
{
    public class GeoLocation
    {
        private double latitude = 0;
        private double longitude = 0;
        private String formattedAddress = "";

        public GeoLocation()
        {

        }

        public GeoLocation(double latitude, double longitude, String formattedAddress)
        {
            this.latitude = latitude;
            this.longitude = longitude;
            this.formattedAddress = formattedAddress;
        }

        public double Latitude
        {
            get { return latitude; }
            set { latitude = value; }
        }

        public double Longitude
        {
            get { return longitude; }
            set { longitude = value; }
        }

        public String FormattedAddress
        {
            get { return formattedAddress; }
            set { formattedAddress = value; }
        }
    }
}
