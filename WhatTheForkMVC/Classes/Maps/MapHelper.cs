using System;
using System.Data;
using System.Threading;
using WhatTheForkMVC.Database;

namespace WhatTheForkMVC.Classes.Maps
{
    public class MapHelper
    {
        GeoapifyClient objGeoapify = new GeoapifyClient();
        MapDB objMapDB = new MapDB();

        public GeoapifyClient Geoapify
        {
            get { return objGeoapify; }
        }

        public String MakeAddress(String street, String city, String state, String zipCode)
        {
            return street + ", " + city + ", " + state + " " + zipCode;
        }

        public GeoLocation GetRestaurantLocation(DataRow row)
        {
            if (row["Latitude"] != DBNull.Value && row["Longitude"] != DBNull.Value)
            {
                return new GeoLocation(Convert.ToDouble(row["Latitude"]), Convert.ToDouble(row["Longitude"]),
                    MakeAddress(row["StreetAddress"].ToString(), row["City"].ToString(), row["State"].ToString(), row["ZipCode"].ToString()));
            }

            String address = MakeAddress(row["StreetAddress"].ToString(), row["City"].ToString(),
                row["State"].ToString(), row["ZipCode"].ToString());
            GeoLocation location = objGeoapify.FindAddress(address);

            if (location != null)
            {
                objMapDB.SaveLocation(Convert.ToInt32(row["RestaurantID"]), location);
                Thread.Sleep(220);
            }
            return location;
        }

        public GeoLocation GetRestaurantLocation(int restaurantID)
        {
            DataSet dsLocation = objMapDB.GetLocation(restaurantID);
            if (dsLocation.Tables[0].Rows.Count == 0)
            {
                return null;
            }
            return GetRestaurantLocation(dsLocation.Tables[0].Rows[0]);
        }

        public void UpdateLocation(int restaurantID, String street, String city, String state, String zipCode)
        {
            if (!objGeoapify.HasKey)
            {
                return;
            }

            try
            {
                GeoLocation location = objGeoapify.FindAddress(MakeAddress(street, city, state, zipCode));
                if (location != null)
                {
                    objMapDB.SaveLocation(restaurantID, location);
                }
            }
            catch (Exception ex)
            {
            }
        }
    }
}
