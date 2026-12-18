using Microsoft.AspNetCore.Mvc;
using System.Data;
using WhatTheForkMVC.Chatbot;
using WhatTheForkMVC.Classes;
using WhatTheForkMVC.Classes.Login;
using WhatTheForkMVC.Classes.Maps;
using WhatTheForkMVC.Classes.Restaurant;
using WhatTheForkMVC.Classes.Reviews;
using WhatTheForkMVC.Database;
using WhatTheForkMVC.Views.Chatbot;


namespace WhatTheForkMVC.Controllers
{
    public class RestaurantController : Controller
    {
        RestaurantDB objRestaurantDB = new RestaurantDB();
        AccountDB objAccountDB = new AccountDB();
        SearchLogDB objSearchLogDB = new SearchLogDB();
        RestaurantFormHelper objHelper = new RestaurantFormHelper();
        SearchSerializer objSerializer = new SearchSerializer();
        RestaurantValidator objValidator = new RestaurantValidator();
        ReviewValidator objPhotoValidator = new ReviewValidator();
        MapHelper objMapHelper = new MapHelper();

        public IActionResult Search()
        {
            DataSet dsResults = null;

            try
            {
                LoadFilters();

                if (HttpContext.Session.GetString("SearchCuisines") != null)
                {
                    SearchCriteria objCriteria = new SearchCriteria();
                    objCriteria.CuisineList = HttpContext.Session.GetString("SearchCuisines");
                    objCriteria.City = HttpContext.Session.GetString("SearchCity");
                    objCriteria.State = HttpContext.Session.GetString("SearchState");
                    
                    if (HttpContext.Session.GetInt32("SearchPrice") != null)
                    {
                        objCriteria.MaxPrice = (int)HttpContext.Session.GetInt32("SearchPrice");
                    }

                    dsResults = ShowResults(objCriteria);
                }
            }
            catch (Exception ex)
            {
                ViewData["Error"] = "An error occurred while loading the search page. Please try again later.";
            }

            return View(dsResults);
        }

        [HttpPost]
        public IActionResult Search(int[] cuisines, String location, int maxPrice, String command)
        {
            if (cuisines == null)
            {
                cuisines = new int[0];
            }
            if (location == null)
            {
                location = "";
            }

            SearchCriteria objCriteria = GetSearchCriteria(cuisines, location, maxPrice);
            DataSet dsResults = null;

            try
            {
                LoadFilters();
                ViewData["SelectedCuisines"] = "," + objCriteria.CuisineList + ",";
                ViewData["SelectedLocation"] = location;
                ViewData["SelectedPrice"] = maxPrice;

                if (command == "All")
                {
                    ViewData["SelectedCuisines"] = "all";
                    return View(dsResults);
                }

                if (command == "Clear")
                {
                    ViewData["SelectedCuisines"] = "";
                    ViewData["SelectedPrice"] = 0;
                    return View(dsResults);
                }

                if (objCriteria.CuisineList == "")
                {
                    ViewData["Validation"] = "Please select at least one cuisine.";
                    return View(dsResults);
                }

                HttpContext.Session.SetString("SearchCuisines", objCriteria.CuisineList);
                HttpContext.Session.SetString("SearchCity", objCriteria.City);
                HttpContext.Session.SetString("SearchState", objCriteria.State);
                HttpContext.Session.SetInt32("SearchPrice", objCriteria.MaxPrice);

                dsResults = ShowResults(objCriteria);
                SaveLastSearch(objCriteria);
            }
            catch (Exception ex)
            {
                ViewData["Error"] = "An error occurred while searching for restaurants. Please try again later.";
            }

 

            return View(dsResults);
        }

        public IActionResult LastSearch()
        {
            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);
            if (objUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            DataSet dsResults = null;

            try
            {
                LoadFilters();

                Byte[] searchData = objAccountDB.GetSavedSearch(objUser.UserID);
                if (searchData == null)
                {
                    ViewData["Validation"] = "You don't have a saved search yet. Pick your cuisines and a location below.";
                    return View("Search", dsResults);
                }

                SearchCriteria objCriteria = objSerializer.Deserialize(searchData);

                HttpContext.Session.SetString("SearchCuisines", objCriteria.CuisineList);
                HttpContext.Session.SetString("SearchCity", objCriteria.City);
                HttpContext.Session.SetString("SearchState", objCriteria.State);
                HttpContext.Session.SetInt32("SearchPrice", objCriteria.MaxPrice);

                dsResults = ShowResults(objCriteria);
            }
            catch (Exception ex)
            {
                ViewData["Error"] = "We couldn't load your last search right now. Please try again later.";
            }

            return View("Search", dsResults);
        }

        private void SaveLastSearch(SearchCriteria criteria)
        {
            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);
            if (objUser == null)
            {
                return;
            }

            try
            {
                criteria.Description = ViewData["Criteria"].ToString();
                criteria.SavedDate = DateTime.Now;
                objAccountDB.SaveSearch(objUser.UserID, objSerializer.Serialize(criteria));
                objSearchLogDB.AddSearchLog(objUser.UserID, criteria);
            }
            catch (Exception ex)
            {
            }
        }

        private void LoadFilters()
        {
            ViewData["Cuisines"] = objRestaurantDB.GetCuisines();
            ViewData["Locations"] = objRestaurantDB.GetLocations();
            ViewData["SelectedCuisines"] = "";
            ViewData["SelectedLocation"] = "";
            ViewData["SelectedPrice"] = 0;
        }

        private SearchCriteria GetSearchCriteria(int[] cuisines, String location, int maxPrice)
        {
            SearchCriteria objCriteria = new SearchCriteria();

            String cuisineList = "";
            foreach (int cuisineID in cuisines)
            {
                if (cuisineList != "")
                {
                    cuisineList += ",";
                }
                cuisineList += cuisineID;
            }
            objCriteria.CuisineList = cuisineList;

            String[] parts = location.Split('|');
            if (parts.Length == 2)
            {
                objCriteria.City = parts[0];
                objCriteria.State = parts[1];
            }
            objCriteria.MaxPrice = maxPrice;
            return objCriteria;
        }

        private DataSet ShowResults(SearchCriteria criteria)
        {
            DataSet dsResults = objRestaurantDB.SearchRestraurants(criteria);

            int count = dsResults.Tables[0].Rows.Count;
            if (count == 1)
            {
                ViewData["ResultCount"] = "1 restaurant found";
            }
            else
            {
                ViewData["ResultCount"] = count + " restaurants found";
            }

            ViewData["Criteria"] = GetCriteriaDescription(criteria);
            ViewData["SelectedCuisines"] = "," + criteria.CuisineList + ",";

            if (!criteria.IsAllLocations)
            {
                ViewData["SelectedLocation"] = criteria.City + "|" + criteria.State;
            }

            return dsResults;
        }

        private String GetCriteriaDescription(SearchCriteria criteria)
        {
            String cuisineNames = "";
            String selected = "," + criteria.CuisineList + ",";
            DataSet dsCuisines = (DataSet)ViewData["Cuisines"];

            foreach (DataRow row in dsCuisines.Tables[0].Rows)
            {
                if (selected.Contains("," + row["CuisineID"] + ","))
                {
                    if (cuisineNames != "")
                    {
                        cuisineNames += ", ";
                    }
                    cuisineNames += row["CuisineName"].ToString();
                }
            }

            String location = "All Locations";
            if (!criteria.IsAllLocations)
            {
                location = criteria.City + ", " + criteria.State;
            }

            String price = "Any price";
            if (criteria.MaxPrice > 0)
            {
                price = new String('$', criteria.MaxPrice) + " or less";
            }

            return cuisineNames + " | " + location + " | " + price;
        }

        public IActionResult Profile(int id)
        {
            try
            {
                DataSet dsRestaurant = objRestaurantDB.GetRestaurant(id);
                if (dsRestaurant.Tables[0].Rows.Count == 0)
                {
                    ViewData["MessageTitle"] = "Restaurant not found";
                    ViewData["MessageText"] = "We couldn't find that restaurant. Try searching again.";
                    return View("Profile");
                }

                DataRow restaurant = dsRestaurant.Tables[0].Rows[0];
                ViewData["Restaurant"] = restaurant;
                ViewData["Title"] = restaurant["RestaurantName"].ToString();

                ShowPhotos(id, restaurant);

                ViewData["Hours"] = objRestaurantDB.GetHours(id);
                ViewData["SocialLinks"] = objRestaurantDB.GetSocialLinks(id);

                ReviewApiClient objReviewApi = new ReviewApiClient(Request);
                ViewData["Reviews"] = objReviewApi.GetReviewsForRestaurant(id);

                UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);
                if (objUser == null)
                {
                    ViewData["WriteReviewText"] = "Log in to write a review";
                    ViewData["WriteReviewUrl"] = "~/Account/Login";
                    ViewData["ShowReserve"] = true;
                }
                else if (objUser.IsReviewer)
                {
                    ViewData["WriteReviewText"] = "Write a Review";
                    ViewData["WriteReviewUrl"] = "~/Review/WriteReview/" + id;
                    ViewData["ShowReserve"] = true;
                }
                else
                {
                    ViewData["ShowReserve"] = false;
                }

                ShowMap(id);
            }
            catch (Exception ex)
            {
                ViewData["MessageTitle"] = "Something went wrong";
                ViewData["MessageText"] = "Error loading restaurant. Please try again later.";
                ViewData["Restaurant"] = null;
            }

            return View("Profile");
        }

        private void ShowMap(int restaurantID)
        {
            try
            {
                if (objMapHelper.Geoapify.HasKey)
                {
                    GeoLocation location = objMapHelper.GetRestaurantLocation(restaurantID);
                    if (location != null)
                    {
                        String marker = objMapHelper.Geoapify.MakeMarker(location, "#e4572e", "");
                        ViewData["MapImage"] = objMapHelper.Geoapify.GetMapImage(marker, 600, 320, location, 15);
                    }
                }
            }
            catch (Exception ex)
            {
                ViewData["MapImage"] = "";
            }
        }

        private void ShowPhotos(int restaurantID, DataRow restaurant)
        {
            String logoUrl = "https://raw.githubusercontent.com/HecatesRevenge/What-The-Fork-Images/main/Placeholders/logo.svg";
            if (restaurant["LogoImagePath"] != DBNull.Value && restaurant["LogoImagePath"].ToString() != "")
            {
                logoUrl = restaurant["LogoImagePath"].ToString();
            }

            String coverUrl = "";
            if (restaurant["CoverImagePath"] != DBNull.Value)
            {
                coverUrl = restaurant["CoverImagePath"].ToString();
            }

            DataSet dsPhotos = objHelper.GetPhotos(restaurantID);
            DataTable objGallery = dsPhotos.Tables[0].Clone();

            foreach (DataRow row in dsPhotos.Tables[0].Rows)
            {
                String photoType = row["PhotoType"].ToString();

                if (photoType == "Logo")
                {
                    logoUrl = row["ImageUrl"].ToString();
                }
                else if (photoType == "Profile")
                {
                    coverUrl = row["ImageUrl"].ToString();
                }
                else if (photoType == "Gallery")
                {
                    objGallery.ImportRow(row);
                }
            }

            ViewData["LogoUrl"] = logoUrl;
            ViewData["CoverUrl"] = coverUrl;
            ViewData["Gallery"] = objGallery;
        }

        public IActionResult ManageRestaurant()
        {
            if (!CheckRepresentative())
            {
                return View("ManageRestaurant", new Restaurant());
            }

            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);
            Restaurant objRestaurant = new Restaurant();

            try
            {
                DataSet dsRestaurant = objRestaurantDB.GetResturantByRep(objUser.UserID);

                if (dsRestaurant.Tables[0].Rows.Count > 0)
                {
                    DataRow row = dsRestaurant.Tables[0].Rows[0];
                    objRestaurant.RestaurantID = Convert.ToInt32(row["RestaurantID"]);
                    objRestaurant.RestaurantName = row["RestaurantName"].ToString();
                    objRestaurant.CuisineID = Convert.ToInt32(row["CuisineID"]);
                    objRestaurant.PriceRange = Convert.ToInt32(row["PriceRange"]);
                    objRestaurant.Description = objHelper.GetText(row["Description"]);
                    objRestaurant.OwnerName = objHelper.GetText(row["OwnerName"]);
                    objRestaurant.StreetAddress = objHelper.GetText(row["StreetAddress"]);
                    objRestaurant.City = objHelper.GetText(row["City"]);
                    objRestaurant.State = objHelper.GetText(row["State"]);
                    objRestaurant.ZipCode = objHelper.GetText(row["ZipCode"]);
                    objRestaurant.Phone = objHelper.GetText(row["Phone"]);
                    objRestaurant.Email = objHelper.GetText(row["Email"]);
                    objRestaurant.WebsiteUrl = objHelper.GetText(row["WebsiteUrl"]);
                }

                LoadManageLists(objRestaurant.RestaurantID);
                ViewData["Hours"] = objHelper.GetHoursTable(objRestaurant.RestaurantID);
                ViewData["SocialLinks"] = objHelper.GetSocialLinksTable(objRestaurant.RestaurantID);
            }
            catch (Exception ex)
            {
                ShowManageMessage("Something went wrong",
                    "We couldn't load your restaurant right now. Please try again later.",
                    "~/Dashboard/Index", "Back to my dashboard");
                return View("ManageRestaurant", objRestaurant);
            }

            if (HttpContext.Session.GetString("RestaurantMessage") != null)
            {
                ViewData["Message"] = HttpContext.Session.GetString("RestaurantMessage");
                HttpContext.Session.Remove("RestaurantMessage");
            }

            return View("ManageRestaurant", objRestaurant);
        }

        [HttpPost]
        public IActionResult ManageRestaurant(String restaurantName, int cuisineID, int priceRange, String description,
            String ownerName, String streetAddress, String city, String state, String zipCode, String phone,
            String email, String websiteUrl, String[] openTimes, String[] closeTimes, int[] closedDays,
            int[] platformIDs, String[] platformNames, String[] links)
        {
            if (!CheckRepresentative())
            {
                return View("ManageRestaurant", new Restaurant());
            }

            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);

            Restaurant objRestaurant = new Restaurant();
            objRestaurant.RepUserID = objUser.UserID;
            objRestaurant.RestaurantName = CleanText(restaurantName);
            objRestaurant.CuisineID = cuisineID;
            objRestaurant.PriceRange = priceRange;
            objRestaurant.Description = CleanText(description);
            objRestaurant.OwnerName = CleanText(ownerName);
            objRestaurant.StreetAddress = CleanText(streetAddress);
            objRestaurant.City = CleanText(city);
            objRestaurant.State = CleanText(state);
            objRestaurant.ZipCode = CleanText(zipCode);
            objRestaurant.Phone = CleanText(phone);
            objRestaurant.Email = CleanText(email);
            objRestaurant.WebsiteUrl = CleanText(websiteUrl);

            if (openTimes == null || openTimes.Length != 7)
            {
                openTimes = new String[7];
            }
            if (closeTimes == null || closeTimes.Length != 7)
            {
                closeTimes = new String[7];
            }
            if (closedDays == null)
            {
                closedDays = new int[0];
            }
            if (platformIDs == null || platformNames == null || links == null)
            {
                platformIDs = new int[0];
                platformNames = new String[0];
                links = new String[0];
            }

            DataTable objHours = objHelper.GetHoursTable(0);
            for (int day = 1; day <= 7; day++)
            {
                DataRow row = objHours.Rows[day - 1];
                row["OpenTime"] = CleanText(openTimes[day - 1]);
                row["CloseTime"] = CleanText(closeTimes[day - 1]);
                row["IsClosed"] = closedDays.Contains(day);
            }

            DataTable objLinks = new DataTable();
            objLinks.Columns.Add("PlatformID", typeof(int));
            objLinks.Columns.Add("PlatformName", typeof(String));
            objLinks.Columns.Add("LinkUrl", typeof(String));
            for (int i = 0; i < platformIDs.Length; i++)
            {
                objLinks.Rows.Add(platformIDs[i], platformNames[i], CleanText(links[i]));
            }

            String errors = objValidator.CheckRestaurantInfo(objRestaurant.RestaurantName, objRestaurant.CuisineID,
                objRestaurant.PriceRange, objRestaurant.Description, objRestaurant.StreetAddress, objRestaurant.City,
                objRestaurant.State, objRestaurant.ZipCode, objRestaurant.Phone, objRestaurant.Email,
                objRestaurant.WebsiteUrl, objRestaurant.OwnerName);

            foreach (DataRow row in objHours.Rows)
            {
                errors = errors + objValidator.CheckHours(row["Day"].ToString(), Convert.ToBoolean(row["IsClosed"]),
                    row["OpenTime"].ToString(), row["CloseTime"].ToString());
            }

            foreach (DataRow row in objLinks.Rows)
            {
                errors = errors + objValidator.CheckLink(row["PlatformName"].ToString(), row["LinkUrl"].ToString());
            }

            String message = "";

            try
            {
                int restaurantID = objHelper.GetRestaurantID(objUser.UserID);
                objRestaurant.RestaurantID = restaurantID;

                if (errors != "")
                {
                    return ShowManageError(errors, objRestaurant, objHours, objLinks);
                }

                if (restaurantID == 0)
                {
                    restaurantID = objRestaurantDB.AddRestaurant(objRestaurant);
                    if (restaurantID < 1)
                    {
                        return ShowManageError("Your restaurant couldn't be added. Please try again later.",
                            objRestaurant, objHours, objLinks);
                    }
                    message = objRestaurant.RestaurantName + " was added.";
                }
                else
                {
                    if (objRestaurantDB.UpdateRestaurant(objRestaurant) < 1)
                    {
                        return ShowManageError("Your changes couldn't be saved. Please try again later.",
                            objRestaurant, objHours, objLinks);
                    }
                    message = "Your changes to " + objRestaurant.RestaurantName + " were saved.";
                }

                objHelper.SaveHours(restaurantID, openTimes, closeTimes, closedDays);
                objHelper.SaveSocialLinks(restaurantID, platformIDs, links);
                objMapHelper.UpdateLocation(restaurantID, objRestaurant.StreetAddress, objRestaurant.City,
                    objRestaurant.State, objRestaurant.ZipCode);
            }
            catch (Exception ex)
            {
                ShowManageMessage("Something went wrong",
                    "Your restaurant couldn't be saved right now. Please try again later.",
                    "~/Dashboard/Index", "Back to my dashboard");
                return View("ManageRestaurant", objRestaurant);
            }

            HttpContext.Session.SetString("RestaurantMessage", message);
            return RedirectToAction("ManageRestaurant");
        }

        [HttpPost]
        public IActionResult UploadPhoto(String photoType, String caption, IFormFile photo)
        {
            if (!CheckRepresentative())
            {
                return View("ManageRestaurant", new Restaurant());
            }

            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);
            caption = CleanText(caption);

            String errors = "";
            if (photo == null)
            {
                errors = "Please choose a photo to upload.<br />";
            }
            else
            {
                errors = objPhotoValidator.CheckPhoto(photo.FileName, (int)photo.Length);
            }

            errors = errors + objValidator.CheckCaption(photoType, caption);

            if (errors != "")
            {
                if (photo != null)
                {
                    errors = errors + "Please choose your photo again.";
                }
                HttpContext.Session.SetString("PhotoError", errors);
                return RedirectToAction("ManageRestaurant");
            }

            MemoryStream memStream = new MemoryStream();
            photo.CopyTo(memStream);
            byte[] photoData = memStream.ToArray();
            String imageType = photo.ContentType;

            try
            {
                int restaurantID = objHelper.GetRestaurantID(objUser.UserID);
                if (restaurantID == 0)
                {
                    HttpContext.Session.SetString("PhotoError", "Please save the restaurant before adding photos.");
                    return RedirectToAction("ManageRestaurant");
                }

                if (objHelper.SavePhoto(restaurantID, photoType, caption, photoData, imageType) < 1)
                {
                    HttpContext.Session.SetString("PhotoError", "Error uploading photo. Please try again later.");
                    return RedirectToAction("ManageRestaurant");
                }
            }
            catch (Exception ex)
            {
                HttpContext.Session.SetString("PhotoError", "Your photo couldn't be uploaded right now. Please try again later.");
                return RedirectToAction("ManageRestaurant");
            }

            if (photoType == "Gallery")
            {
                HttpContext.Session.SetString("PhotoMessage", "Your photo was added to your gallery.");
            }
            else if (photoType == "Logo")
            {
                HttpContext.Session.SetString("PhotoMessage", "Your new logo was uploaded.");
            }
            else
            {
                HttpContext.Session.SetString("PhotoMessage", "Your new profile photo was uploaded.");
            }

            return RedirectToAction("ManageRestaurant");
        }

        public IActionResult ConfirmDeletePhoto(int id, String photoType)
        {
            if (photoType == "Gallery")
            {
                HttpContext.Session.SetString("ConfirmDeletePhoto", "Do you want to delete this gallery photo? This action can't be undone.");
            }
            else
            {
                HttpContext.Session.SetString("ConfirmDeletePhoto", "Delete your " + CleanText(photoType).ToLower() + " photo? This can't be undone.");
            }
            HttpContext.Session.SetInt32("DeletePhotoID", id);

            return RedirectToAction("ManageRestaurant");
        }

        [HttpPost]
        public IActionResult DeletePhoto(int photoID)
        {
            if (!CheckRepresentative())
            {
                return View("ManageRestaurant", new Restaurant());
            }

            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);

            try
            {
                int restaurantID = objHelper.GetRestaurantID(objUser.UserID);
                if (objRestaurantDB.DeletePhoto(photoID, restaurantID) == 1)
                {
                    HttpContext.Session.SetString("PhotoMessage", "Your photo was deleted.");
                }
                else
                {
                    HttpContext.Session.SetString("PhotoError", "This photo could not be deleted. ");
                }
            }
            catch (Exception ex)
            {
                HttpContext.Session.SetString("PhotoError", "Photo couldn't be deleted. Please try again later.");
            }

            return RedirectToAction("ManageRestaurant");
        }

        private bool CheckRepresentative()
        {
            UserAccounts objUser = SessionUser.GetUser(HttpContext.Session);

            if (objUser == null)
            {
                ShowManageMessage("Log in to manage your restaurant",
                    "You need a representative account to add or edit a restaurant. Log in, or register for free.",
                    "~/Account/Login", "Log in");
                return false;
            }

            if (!objUser.IsRepresentative)
            {
                ShowManageMessage("Representatives only",
                    "Only restaurant representative accounts can add or edit a restaurant. Reviewers can write reviews from their dashboard.",
                    "~/Dashboard/Index", "Back to my dashboard");
                return false;
            }

            return true;
        }

        private void LoadManageLists(int restaurantID)
        {
            ViewData["Cuisines"] = objHelper.GetCuisines();
            ViewData["States"] = objHelper.GetStates();

            if (restaurantID > 0)
            {
                ViewData["Photos"] = objHelper.GetPhotos(restaurantID);
            }

            if (HttpContext.Session.GetString("PhotoMessage") != null)
            {
                ViewData["PhotoMessage"] = HttpContext.Session.GetString("PhotoMessage");
                HttpContext.Session.Remove("PhotoMessage");
            }

            if (HttpContext.Session.GetString("PhotoError") != null)
            {
                ViewData["PhotoError"] = HttpContext.Session.GetString("PhotoError");
                HttpContext.Session.Remove("PhotoError");
            }

            if (HttpContext.Session.GetString("ConfirmDeletePhoto") != null)
            {
                ViewData["ConfirmDeletePhoto"] = HttpContext.Session.GetString("ConfirmDeletePhoto");
                ViewData["DeletePhotoID"] = HttpContext.Session.GetInt32("DeletePhotoID");
                HttpContext.Session.Remove("ConfirmDeletePhoto");
                HttpContext.Session.Remove("DeletePhotoID");
            }
        }

        private IActionResult ShowManageError(String errors, Restaurant objRestaurant, DataTable objHours, DataTable objLinks)
        {
            ViewData["Error"] = errors;
            LoadManageLists(objRestaurant.RestaurantID);
            ViewData["Hours"] = objHours;
            ViewData["SocialLinks"] = objLinks;
            return View("ManageRestaurant", objRestaurant);
        }

        private String CleanText(String value)
        {
            if (value == null)
            {
                return "";
            }
            return value.Trim();
        }

        private void ShowManageMessage(String title, String text, String linkUrl, String linkText)
        {
            ViewData["MessageTitle"] = title;
            ViewData["MessageText"] = text;
            ViewData["MessageLink"] = linkUrl;
            ViewData["MessageLinkText"] = linkText;
        }
    }
}
