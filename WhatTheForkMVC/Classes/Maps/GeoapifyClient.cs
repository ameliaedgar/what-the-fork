using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace WhatTheForkMVC.Classes.Maps
{
    public class GeoapifyClient
    {
        private String apiKey = "";
        private String apiUrl = "https://api.geoapify.com/v1/";
        private String mapUrl = "https://maps.geoapify.com/v1/staticmap";
        private JsonSerializerOptions jsonOptions = new JsonSerializerOptions();
        private CultureInfo culture = CultureInfo.InvariantCulture;

        public GeoapifyClient()
        {
            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            apiKey = config["Geoapify:ApiKey"];
            jsonOptions.PropertyNameCaseInsensitive = true;
            jsonOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        }

        public String ApiKey
        {
            get { return apiKey; }
        }

        public bool HasKey
        {
            get { return apiKey != null && apiKey != ""; }
        }

        public GeoLocation FindAddress(String address)
        {
            HttpClient client = new HttpClient();
            String url = apiUrl + "geocode/search?text=" + Uri.EscapeDataString(address)
                + "&filter=countrycode:us&limit=1&format=json&apiKey=" + apiKey;
            HttpResponseMessage response = client.GetAsync(url).Result;

            if (response.StatusCode == HttpStatusCode.OK || response.IsSuccessStatusCode)
            {
                String content = response.Content.ReadAsStringAsync().Result;
                GeocodeResponse geocode = JsonSerializer.Deserialize<GeocodeResponse>(content, jsonOptions);

                if (geocode != null && geocode.Results != null && geocode.Results.Count > 0)
                {
                    GeocodeResult result = geocode.Results[0];
                    String formatted = address;
                    if (result.Formatted != null)
                    {
                        formatted = result.Formatted;
                    }
                    return new GeoLocation(result.Lat, result.Lon, formatted);
                }
            }
            return null;
        }

        public List<TravelInfo> GetTravelTimes(GeoLocation start, List<GeoLocation> places, String mode)
        {
            List<TravelInfo> lstTravel = new List<TravelInfo>();
            foreach (GeoLocation place in places)
            {
                lstTravel.Add(new TravelInfo());
            }

            if (places.Count == 0)
            {
                return lstTravel;
            }

            MatrixRequest matrix = new MatrixRequest();
            matrix.Mode = mode;
            matrix.Sources = new List<MatrixPoint>();
            matrix.Targets = new List<MatrixPoint>();
            matrix.Sources.Add(MakePoint(start));
            foreach (GeoLocation place in places)
            {
                matrix.Targets.Add(MakePoint(place));
            }

            String jsonMatrix = JsonSerializer.Serialize(matrix, jsonOptions);
            StringContent requestBody = new StringContent(jsonMatrix);
            requestBody.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.PostAsync(apiUrl + "routematrix?apiKey=" + apiKey, requestBody).Result;

            if (response.StatusCode == HttpStatusCode.OK || response.IsSuccessStatusCode)
            {
                String content = response.Content.ReadAsStringAsync().Result;
                MatrixResponse result = JsonSerializer.Deserialize<MatrixResponse>(content, jsonOptions);

                if (result != null && result.SourcesToTargets != null && result.SourcesToTargets.Count > 0)
                {
                    foreach (MatrixCell cell in result.SourcesToTargets[0])
                    {
                        if (cell != null && cell.Distance != null && cell.Time != null && cell.TargetIndex < lstTravel.Count)
                        {
                            TravelInfo travel = lstTravel[cell.TargetIndex];
                            travel.Miles = MetersToMiles((double)cell.Distance);
                            travel.Minutes = Math.Round((double)cell.Time / 60);
                            travel.HasRoute = true;
                        }
                    }
                }
            }
            return lstTravel;
        }

        public String GetMapImage(String markers, int width, int height, GeoLocation center, int zoom)
        {
            HttpClient client = new HttpClient();
            String url = mapUrl + "?style=osm-bright&format=jpeg&width=" + width + "&height=" + height
                + "&scaleFactor=2&marker=" + markers + "&apiKey=" + apiKey;

            if (center != null)
            {
                url = url + "&center=lonlat:" + MakeLonLat(center) + "&zoom=" + zoom;
            }

            HttpResponseMessage response = client.GetAsync(url).Result;

            if (response.StatusCode == HttpStatusCode.OK || response.IsSuccessStatusCode)
            {
                Byte[] imageData = response.Content.ReadAsByteArrayAsync().Result;
                return "data:image/jpeg;base64," + Convert.ToBase64String(imageData);
            }
            return "";
        }

        public String MakeMarker(GeoLocation place, String color, String text)
        {
            String marker = "lonlat:" + MakeLonLat(place) + ";type:material;color:" + Uri.EscapeDataString(color) + ";size:large";
            if (text != "")
            {
                marker = marker + ";text:" + Uri.EscapeDataString(text);
            }
            return marker;
        }

        public double GetStraightMiles(GeoLocation start, GeoLocation end)
        {
            double earthMiles = 3958.8;
            double startLat = ToRadians(start.Latitude);
            double endLat = ToRadians(end.Latitude);
            double latChange = ToRadians(end.Latitude - start.Latitude);
            double lonChange = ToRadians(end.Longitude - start.Longitude);

            double a = Math.Sin(latChange / 2) * Math.Sin(latChange / 2)
                + Math.Cos(startLat) * Math.Cos(endLat) * Math.Sin(lonChange / 2) * Math.Sin(lonChange / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return Math.Round(earthMiles * c, 1);
        }

        private MatrixPoint MakePoint(GeoLocation place)
        {
            MatrixPoint point = new MatrixPoint();
            point.Location = new double[] { place.Longitude, place.Latitude };
            return point;
        }

        private String MakeLonLat(GeoLocation place)
        {
            return place.Longitude.ToString(culture) + "," + place.Latitude.ToString(culture);
        }

        private double MetersToMiles(double meters)
        {
            return Math.Round(meters / 1609.344, 1);
        }

        private double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }
    }
}
