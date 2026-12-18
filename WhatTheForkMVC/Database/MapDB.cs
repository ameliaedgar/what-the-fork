using Microsoft.Data.SqlClient;
using System;
using System.Data;
using WhatTheForkMVC.Classes;
using WhatTheForkMVC.Classes.Maps;

namespace WhatTheForkMVC.Database
{
    public class MapDB
    {
        DBConnect odjDB = new DBConnect();

        public int SaveLocation(int restaurantID, GeoLocation location)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_SaveRestaurantLocation";
            objCommand.Parameters.AddWithValue("@RestaurantID", restaurantID);
            objCommand.Parameters.AddWithValue("@Latitude", Math.Round(location.Latitude, 6));
            objCommand.Parameters.AddWithValue("@Longitude", Math.Round(location.Longitude, 6));
            objCommand.Parameters.AddWithValue("@FormattedAddress", location.FormattedAddress);
            return odjDB.DoUpdateUsingCmdObj(objCommand);
        }

        public DataSet GetLocation(int restaurantID)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetRestaurantLocation";
            objCommand.Parameters.AddWithValue("@RestaurantID", restaurantID);
            return odjDB.GetDataSetUsingCmdObj(objCommand);
        }

        public DataSet GetAllLocations()
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetAllRestaurantLocations";
            return odjDB.GetDataSetUsingCmdObj(objCommand);
        }
    }
}
