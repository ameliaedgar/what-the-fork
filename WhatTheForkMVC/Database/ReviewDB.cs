using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using WhatTheForkMVC.Classes;
using Microsoft.Data.SqlClient;
using WhatTheForkMVC.Classes.Reviews;


namespace WhatTheForkMVC.Database
{
    public class ReviewDB
    {
        DBConnect odjDB = new DBConnect();

        public DataSet GetReviews(int restaurantID)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetReviewsByRestaurantID";
            objCommand.Parameters.AddWithValue("@RestaurantID", restaurantID);

            DataSet results = odjDB.GetDataSetUsingCmdObj(objCommand);


            DataTable objTable = results.Tables[0];
            objTable.Columns.Add("ReviewerName", typeof(String));
            objTable.Columns.Add("ReviewerHome", typeof(String));

            foreach (DataRow row in objTable.Rows)
            {
                String lastName = row["LastName"].ToString();
                String lastInitial = "";
                if (lastName.Length > 0)
                    lastInitial = " " + lastName.Substring(0, 1) + ".";

                row["ReviewerName"] = row["FirstName"].ToString() + lastInitial;

                if (row["HomeCity"] == DBNull.Value || row["HomeState"] == DBNull.Value)
                    row["ReviewerHome"] = "";
                else
                    row["ReviewerHome"] = row["HomeCity"].ToString() + ", " + row["HomeState"].ToString();
            }

            return results;

        }

        public int GetReviewerID(int userID)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetReviewerID";
            objCommand.Parameters.AddWithValue("@UserID", userID);

            DataSet ds = odjDB.GetDataSetUsingCmdObj(objCommand);

            if (ds.Tables[0].Rows.Count == 0)
            {
                return 0;
            }
            return Convert.ToInt32(ds.Tables[0].Rows[0]["ReviewerID"]);

        }

        public DataSet GetReviewsByReviewer(int reviewerID)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetReviewsByReviewer";
            objCommand.Parameters.AddWithValue("@ReviewerID", reviewerID);

            return odjDB.GetDataSetUsingCmdObj(objCommand);
        }

        public List<Review> GetReviewList(int restaurantID)
        {
            List<Review> reviews = new List<Review>();
            DataSet ds = GetReviews(restaurantID);

            foreach (DataRow row in ds.Tables[0].Rows)
            {
                Review objReview = new Review();
                objReview.ReviewID = Convert.ToInt32(row["ReviewID"]);
                objReview.RestaurantID = restaurantID;
                objReview.ReviewTitle = row["ReviewTitle"].ToString();
                objReview.ReviewText = row["ReviewText"].ToString();
                objReview.FoodRating = Convert.ToInt32(row["FoodRating"]);
                objReview.ServiceRating = Convert.ToInt32(row["ServiceRating"]);
                objReview.PriceRating = Convert.ToInt32(row["PriceRating"]);
                objReview.ReviewDate = Convert.ToDateTime(row["ReviewDate"]);
                objReview.HelpfulCount = Convert.ToInt32(row["HelpfulCount"]);
                objReview.NotHelpfulCount = Convert.ToInt32(row["NotHelpfulCount"]);
                objReview.ReviewerName = row["ReviewerName"].ToString();
                objReview.ReviewerHome = row["ReviewerHome"].ToString();

                if (row["AtmosphereRating"] != DBNull.Value)
                {
                    objReview.AtmosphereRating = Convert.ToInt32(row["AtmosphereRating"]);
                }

                if (row["VisitDate"] != DBNull.Value)
                {
                    objReview.VisitDate = Convert.ToDateTime(row["VisitDate"]);
                }

                if (row["ResponseText"] != DBNull.Value)
                {
                    objReview.ResponseText = row["ResponseText"].ToString();
                }

                if (row["ReviewPhoto"] != DBNull.Value)
                {
                    objReview.ReviewPhoto = (byte[])row["ReviewPhoto"];
                    objReview.ReviewPhotoType = row["ReviewPhotoType"].ToString();
                }

                reviews.Add(objReview);
            }
            return reviews;
        }

        public List<Review> GetReviewListByReviewer(int reviewerID)
        {
            List<Review> reviews = new List<Review>();
            DataSet ds = GetReviewsByReviewer(reviewerID);
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                Review objReview = new Review();
                objReview.ReviewID = Convert.ToInt32(row["ReviewID"]);
                objReview.RestaurantID = Convert.ToInt32(row["RestaurantID"]);
                objReview.ReviewerID = reviewerID;
                objReview.RestaurantName = row["RestaurantName"].ToString();
                objReview.ReviewTitle = row["ReviewTitle"].ToString();
                objReview.FoodRating = Convert.ToInt32(row["FoodRating"]);
                objReview.ServiceRating = Convert.ToInt32(row["ServiceRating"]);
                objReview.PriceRating = Convert.ToInt32(row["PriceRating"]);
                objReview.ReviewDate = Convert.ToDateTime(row["ReviewDate"]);

                if (row["AtmosphereRating"] != DBNull.Value)
                {
                    objReview.AtmosphereRating = Convert.ToInt32(row["AtmosphereRating"]);
                }

                if (row["VisitDate"] != DBNull.Value)
                {
                    objReview.VisitDate = Convert.ToDateTime(row["VisitDate"]);
                }
                reviews.Add(objReview);
            }
            return reviews;
        }
        public Review GetReviewByID(int reviewID, int reviewerID)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetReviewByID";

            objCommand.Parameters.AddWithValue("@ReviewID", reviewID);
            objCommand.Parameters.AddWithValue("@ReviewerID", reviewerID);

            DataSet ds = odjDB.GetDataSetUsingCmdObj(objCommand);

            if (ds.Tables[0].Rows.Count == 0)
            {
                return null;
            }

            DataRow row = ds.Tables[0].Rows[0];
            Review objReview = new Review();
            objReview.ReviewID = Convert.ToInt32(row["ReviewID"]);
            objReview.RestaurantID = Convert.ToInt32(row["RestaurantID"]);
            objReview.ReviewerID = reviewerID;
            objReview.ReviewTitle = row["ReviewTitle"].ToString();
            objReview.ReviewText = row["ReviewText"].ToString();
            objReview.FoodRating = Convert.ToInt32(row["FoodRating"]);
            objReview.ServiceRating = Convert.ToInt32(row["ServiceRating"]);
            objReview.PriceRating = Convert.ToInt32(row["PriceRating"]);

            if (row["AtmosphereRating"] != DBNull.Value)
            {
                objReview.AtmosphereRating = Convert.ToInt32(row["AtmosphereRating"]);
            }

            if (row["VisitDate"] != DBNull.Value)
            {
                objReview.VisitDate = Convert.ToDateTime(row["VisitDate"]);

            }

            if (row["ReviewPhoto"] != DBNull.Value)
            {
                objReview.ReviewPhoto = (byte[])row["ReviewPhoto"];
                objReview.ReviewPhotoType = row["ReviewPhotoType"].ToString();
            }

            return objReview;

        }

        public int AddReview(Review theReview)
        {
            SqlCommand odjCommand = new SqlCommand();
            odjCommand.CommandType = CommandType.StoredProcedure;
            odjCommand.CommandText = "TP_AddReview";

            odjCommand.Parameters.AddWithValue("@RestaurantID", theReview.RestaurantID);
            odjCommand.Parameters.AddWithValue("@ReviewerID", theReview.ReviewerID);
            odjCommand.Parameters.AddWithValue("@VisitDate", theReview.VisitDate);
            odjCommand.Parameters.AddWithValue("@ReviewTitle", theReview.ReviewTitle);
            odjCommand.Parameters.AddWithValue("@ReviewText", theReview.ReviewText);
            odjCommand.Parameters.AddWithValue("@FoodRating", theReview.FoodRating);
            odjCommand.Parameters.AddWithValue("@ServiceRating", theReview.ServiceRating);
            odjCommand.Parameters.AddWithValue("@AtmosphereRating", theReview.AtmosphereRating);
            odjCommand.Parameters.AddWithValue("@PriceRating", theReview.PriceRating);
            AddPhotoParameters(odjCommand, theReview.ReviewPhoto, theReview.ReviewPhotoType);

            return odjDB.DoUpdateUsingCmdObj(odjCommand);
        }

        public int UpdateReview(Review review)
        {
            SqlCommand odjCommand = new SqlCommand();
            odjCommand.CommandType = CommandType.StoredProcedure;
            odjCommand.CommandText = "TP_UpdateReview";

            odjCommand.Parameters.AddWithValue("@ReviewID", review.ReviewID);
            odjCommand.Parameters.AddWithValue("ReviewerID", review.ReviewerID);
            odjCommand.Parameters.AddWithValue("@VisitDate", review.VisitDate);
            odjCommand.Parameters.AddWithValue("@ReviewTitle", review.ReviewTitle);
            odjCommand.Parameters.AddWithValue("@ReviewText", review.ReviewText);
            odjCommand.Parameters.AddWithValue("@FoodRating", review.FoodRating);
            odjCommand.Parameters.AddWithValue("@ServiceRating", review.ServiceRating);
            odjCommand.Parameters.AddWithValue("@AtmosphereRating", review.AtmosphereRating);
            odjCommand.Parameters.AddWithValue("@PriceRating", review.PriceRating);

            return odjDB.DoUpdateUsingCmdObj(odjCommand);
        }

        public int UpdateReviewPhoto(int review, int reviewerID, byte[] photo, String photoType)
        {
            SqlCommand odjCommand = new SqlCommand();
            odjCommand.CommandType = CommandType.StoredProcedure;
            odjCommand.CommandText = "TP_UpdateReviewPhoto";

            odjCommand.Parameters.AddWithValue("@ReviewID", review);
            odjCommand.Parameters.AddWithValue("@ReviewerID", reviewerID);
            AddPhotoParameters(odjCommand, photo, photoType);

            return odjDB.DoUpdateUsingCmdObj(odjCommand);
        }

        private void AddPhotoParameters(SqlCommand command, byte[] photo, string photoType)
        {
            SqlParameter photoParam = new SqlParameter("@ReviewPhoto", SqlDbType.VarBinary, -1);
            SqlParameter photoTypeParam = new SqlParameter("@ReviewPhotoType", SqlDbType.VarChar, 50);

            if (photo == null || photo.Length == 0)
            {
                photoParam.Value = DBNull.Value;
                photoTypeParam.Value = DBNull.Value;
            }
            else
            {
                photoParam.Value = photo;
                photoTypeParam.Value = photoType;
            }

            command.Parameters.Add(photoParam);
            command.Parameters.Add(photoTypeParam);

        }

        public int DeleteReview(int reviewID, int reviewerID)
        {
            SqlCommand odjCommand = new SqlCommand();
            odjCommand.CommandType = CommandType.StoredProcedure;
            odjCommand.CommandText = "TP_DeleteReview";
            odjCommand.Parameters.AddWithValue("@ReviewID", reviewID);
            odjCommand.Parameters.AddWithValue("@ReviewerID", reviewerID);
            return odjDB.DoUpdateUsingCmdObj(odjCommand);
        }

        public int AddReviewVote(int reviewID, bool isHelpful)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            if (isHelpful)
            {
                objCommand.CommandText = "TP_AddHelpfulVote";
            }
            else
            {
                objCommand.CommandText = "TP_AddNotHelpfulVote";
            }
            objCommand.Parameters.AddWithValue("@ReviewID", reviewID);
            return odjDB.DoUpdateUsingCmdObj(objCommand);
        }


        public int AddReviewResponse(int reviewID, int resturantID, String responseText)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_AddReviewResponse";

            objCommand.Parameters.AddWithValue("@ReviewID", reviewID);
            objCommand.Parameters.AddWithValue("@RestaurantID", resturantID);
            objCommand.Parameters.AddWithValue("@ResponseText", responseText);
            return odjDB.DoUpdateUsingCmdObj(objCommand);
        }

        public DataSet GetRestaurant(int restaurantID)
        {
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetRestaurantByID";
            objCommand.Parameters.AddWithValue("@RestaurantID", restaurantID);
            return odjDB.GetDataSetUsingCmdObj(objCommand);
        }

    }
}