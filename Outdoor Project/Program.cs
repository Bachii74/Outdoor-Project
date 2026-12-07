// Smart Outdoor Activity Planner
// MIS 3013 Project - Hayden Bacci
// Weather data provided by Open-Meteo (https://open-meteo.com)

using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace OutdoorActivityPlanner
{
    // ---------------------------------------------------------------
    // Classes that match the JSON returned by Open-Meteo.
    // Property names must match the JSON keys exactly (like Homework 8).
    // ---------------------------------------------------------------
    public class WeatherResponse
    {
        public double latitude { get; set; }
        public double longitude { get; set; }
        public string timezone { get; set; }
        public Daily daily { get; set; }
    }

    public class Daily
    {
        public string[] time { get; set; }
        public double[] temperature_2m_max { get; set; }
        public double[] temperature_2m_min { get; set; }
        public int[] precipitation_probability_max { get; set; }
        public double[] wind_speed_10m_max { get; set; }
    }

    // ---------------------------------------------------------------
    // Custom class: one day of weather + its recommendation.
    // ---------------------------------------------------------------
    public class DailyForecast
    {
        // Properties
        public string Date { get; set; }
        public double MaxTemp { get; set; }
        public double MinTemp { get; set; }
        public int RainChance { get; set; }
        public double WindSpeed { get; set; }
        public string Result { get; set; }
        public string Reason { get; set; }

        // Constructor
        public DailyForecast(string date, double maxTemp, double minTemp, int rainChance, double windSpeed)
        {
            Date = date;
            MaxTemp = maxTemp;
            MinTemp = minTemp;
            RainChance = rainChance;
            WindSpeed = windSpeed;
            Result = "Not Evaluated";
            Reason = "";
        }

        // Evaluate this day against the user's preferences.
        // Decision rules:
        //   Recommended     - high temp, rain chance, and wind are ALL within the preferences.
        //   Acceptable      - something is outside the preferences, but only slightly
        //                     (temp within 5 F, rain within 15%, wind within 5 mph).
        //   Not Recommended - anything is well outside the preferences.
        public void Evaluate(double minTempPref, double maxTempPref, int maxRainPref, double maxWindPref)
        {
            const double TEMP_TOLERANCE = 5;   // degrees F
            const int RAIN_TOLERANCE = 15;     // percentage points
            const double WIND_TOLERANCE = 5;   // mph

            bool tempOk = MaxTemp >= minTempPref && MaxTemp <= maxTempPref;
            bool rainOk = RainChance <= maxRainPref;
            bool windOk = WindSpeed <= maxWindPref;

            bool tempClose = MaxTemp >= minTempPref - TEMP_TOLERANCE && MaxTemp <= maxTempPref + TEMP_TOLERANCE;
            bool rainClose = RainChance <= maxRainPref + RAIN_TOLERANCE;
            bool windClose = WindSpeed <= maxWindPref + WIND_TOLERANCE;

            if (tempOk && rainOk && windOk)
            {
                Result = "Recommended";
                Reason = "all conditions are within your preferences.";
            }
            else if (!tempClose || !rainClose || !windClose)
            {
                Result = "Not Recommended";
                Reason = "";
                if (!tempClose && MaxTemp < minTempPref)
                {
                    Reason += "high temperature is well below your minimum; ";
                }
                if (!tempClose && MaxTemp > maxTempPref)
                {
                    Reason += "high temperature is well above your maximum; ";
                }
                if (!rainClose)
                {
                    Reason += "precipitation probability significantly exceeds your preference; ";
                }
                if (!windClose)
                {
                    Reason += "wind speed significantly exceeds your preference; ";
                }
                Reason = Reason.TrimEnd(' ', ';') + ".";
            }
            else
            {
                Result = "Acceptable";
                Reason = "";
                if (!tempOk)
                {
                    Reason += "temperature is slightly outside your preferred range; ";
                }
                if (!rainOk)
                {
                    Reason += "precipitation probability slightly exceeds your preference; ";
                }
                if (!windOk)
                {
                    Reason += "wind speed slightly exceeds your preference; ";
                }
                Reason = Reason.TrimEnd(' ', ';') + ".";
            }
        }

        // Turns "2026-12-01" into "Dec 1"
        public string ShortDate()
        {
            DateTime d = DateTime.Parse(Date);
            return d.ToString("MMM d");
        }

        // One formatted row for the report table
        public string ToRow()
        {
            string highLow = Math.Round(MaxTemp) + " / " + Math.Round(MinTemp);
            return ShortDate().PadRight(10) + highLow.PadRight(16) + RainChance.ToString().PadRight(11)
                 + Math.Round(WindSpeed).ToString().PadRight(13) + Result;
        }
    }

    // ---------------------------------------------------------------
    // Main program
    // ---------------------------------------------------------------
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Predefined locations (parallel arrays)
            string[] locationNames = { "Norman, Oklahoma", "Dallas, Texas", "Denver, Colorado", "Reno, Nevada" };
            double[] latitudes = { 35.22, 32.78, 39.74, 39.53 };
            double[] longitudes = { -97.44, -96.80, -104.99, -119.81 };
            string[] timezones = { "America%2FChicago", "America%2FChicago", "America%2FDenver", "America%2FLos_Angeles" };

            HttpClient client = new HttpClient();
            string again = "Y";

            Console.WriteLine("SMART OUTDOOR ACTIVITY PLANNER");
            Console.WriteLine("==============================");

            while (again == "Y")
            {
                // ---------- Requirement 4: user interaction ----------
                Console.WriteLine();
                Console.WriteLine("Select a location:");
                for (int i = 0; i < locationNames.Length; i++)
                {
                    Console.WriteLine((i + 1) + ". " + locationNames[i]);
                }

                Console.Write("Enter your choice: ");
                int choice = Convert.ToInt32(Console.ReadLine());
                while (choice < 1 || choice > locationNames.Length)
                {
                    Console.Write("Invalid choice. Please enter a number from 1 to " + locationNames.Length + ": ");
                    choice = Convert.ToInt32(Console.ReadLine());
                }
                int index = choice - 1;

                Console.Write("Enter your outdoor activity: ");
                string activity = Console.ReadLine();
                while (activity == null || activity.Trim() == "")
                {
                    Console.Write("Activity cannot be blank. Enter your outdoor activity: ");
                    activity = Console.ReadLine();
                }

                Console.Write("Preferred minimum temperature (F): ");
                double minTemp = Convert.ToDouble(Console.ReadLine());
                Console.Write("Preferred maximum temperature (F): ");
                double maxTemp = Convert.ToDouble(Console.ReadLine());
                while (maxTemp <= minTemp || minTemp < -50 || maxTemp > 130)
                {
                    Console.WriteLine("Invalid range. Minimum must be lower than maximum, and between -50 and 130 F.");
                    Console.Write("Preferred minimum temperature (F): ");
                    minTemp = Convert.ToDouble(Console.ReadLine());
                    Console.Write("Preferred maximum temperature (F): ");
                    maxTemp = Convert.ToDouble(Console.ReadLine());
                }

                Console.Write("Maximum precipitation probability (%): ");
                int maxRain = Convert.ToInt32(Console.ReadLine());
                while (maxRain < 0 || maxRain > 100)
                {
                    Console.Write("Must be between 0 and 100. Maximum precipitation probability (%): ");
                    maxRain = Convert.ToInt32(Console.ReadLine());
                }

                Console.Write("Maximum wind speed (mph): ");
                double maxWind = Convert.ToDouble(Console.ReadLine());
                while (maxWind < 0 || maxWind > 100)
                {
                    Console.Write("Must be between 0 and 100. Maximum wind speed (mph): ");
                    maxWind = Convert.ToDouble(Console.ReadLine());
                }

                // ---------- Requirement 1: retrieve data from the API ----------
                string url = "https://api.open-meteo.com/v1/forecast"
                    + "?latitude=" + latitudes[index]
                    + "&longitude=" + longitudes[index]
                    + "&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max,wind_speed_10m_max"
                    + "&temperature_unit=fahrenheit&wind_speed_unit=mph"
                    + "&timezone=" + timezones[index]
                    + "&forecast_days=7";

                Console.WriteLine();
                Console.WriteLine("Retrieving weather forecast...");
                string json = await client.GetStringAsync(url);

                // ---------- Requirement 2: deserialize JSON, store in arrays ----------
                WeatherResponse report = JsonSerializer.Deserialize<WeatherResponse>(json);

                if (report == null || report.daily == null || report.daily.time == null)
                {
                    Console.WriteLine("Sorry, the weather data could not be read. Please try again.");
                    Console.Write("Would you like to try again? (Y/N): ");
                    again = Console.ReadLine().Trim().ToUpper();
                    continue;
                }

                string[] dates = report.daily.time;
                double[] highs = report.daily.temperature_2m_max;
                double[] lows = report.daily.temperature_2m_min;
                int[] rainChances = report.daily.precipitation_probability_max;
                double[] winds = report.daily.wind_speed_10m_max;

                // Make sure every array lines up with the dates array
                if (highs.Length != dates.Length || lows.Length != dates.Length
                    || rainChances.Length != dates.Length || winds.Length != dates.Length)
                {
                    Console.WriteLine("Sorry, the weather data was incomplete. Please try again.");
                    Console.Write("Would you like to try again? (Y/N): ");
                    again = Console.ReadLine().Trim().ToUpper();
                    continue;
                }

                // ---------- Requirement 3: array of objects ----------
                DailyForecast[] forecasts = new DailyForecast[dates.Length];
                for (int i = 0; i < dates.Length; i++)
                {
                    forecasts[i] = new DailyForecast(dates[i], highs[i], lows[i], rainChances[i], winds[i]);
                }

                // ---------- Requirement 5: evaluate each day ----------
                Console.WriteLine("Evaluating your preferences...");
                int recommendedCount = 0;
                int acceptableCount = 0;
                int notRecommendedCount = 0;

                for (int i = 0; i < forecasts.Length; i++)
                {
                    forecasts[i].Evaluate(minTemp, maxTemp, maxRain, maxWind);

                    if (forecasts[i].Result == "Recommended")
                    {
                        recommendedCount++;
                    }
                    else if (forecasts[i].Result == "Acceptable")
                    {
                        acceptableCount++;
                    }
                    else
                    {
                        notRecommendedCount++;
                    }
                }

                // ---------- Requirement 6: build and display the report ----------
                string reportText = "";
                reportText += "SMART OUTDOOR ACTIVITY PLANNER - RECOMMENDATION REPORT\n";
                reportText += "Generated: " + DateTime.Now.ToString("g") + "\n\n";
                reportText += "Location: " + locationNames[index] + "\n";
                reportText += "Activity: " + activity + "\n";
                reportText += "Preferences:\n";
                reportText += "  Temperature range: " + minTemp + " - " + maxTemp + " F\n";
                reportText += "  Max precipitation probability: " + maxRain + "%\n";
                reportText += "  Max wind speed: " + maxWind + " mph\n\n";

                reportText += "Date".PadRight(10) + "High / Low (F)".PadRight(16) + "Rain (%)".PadRight(11)
                            + "Wind (mph)".PadRight(13) + "Result\n";
                reportText += new string('-', 66) + "\n";
                for (int i = 0; i < forecasts.Length; i++)
                {
                    reportText += forecasts[i].ToRow() + "\n";
                }

                reportText += "\nRecommendation Summary\n";
                reportText += "Recommended: " + recommendedCount + " days\n";
                reportText += "Acceptable: " + acceptableCount + " days\n";
                reportText += "Not Recommended: " + notRecommendedCount + " days\n\n";

                reportText += "Reasons for each day:\n";
                for (int i = 0; i < forecasts.Length; i++)
                {
                    reportText += forecasts[i].ShortDate() + ": " + forecasts[i].Result + " - " + forecasts[i].Reason + "\n";
                }

                reportText += "\nWeather data provider: Open-Meteo (https://open-meteo.com)\n";

                Console.WriteLine();
                Console.WriteLine(reportText);

                // ---------- Requirement 7: write results to a file ----------
                Console.Write("Would you like to save this report? (Y/N): ");
                string save = Console.ReadLine().Trim().ToUpper();
                while (save != "Y" && save != "N")
                {
                    Console.Write("Please enter Y or N: ");
                    save = Console.ReadLine().Trim().ToUpper();
                }

                if (save == "Y")
                {
                    string fileName = "WeatherReport.txt";
                    File.WriteAllText(fileName, reportText);
                    Console.WriteLine("Report saved to " + fileName + ".");
                }

                Console.Write("Would you like to evaluate another activity? (Y/N): ");
                again = Console.ReadLine().Trim().ToUpper();
                while (again != "Y" && again != "N")
                {
                    Console.Write("Please enter Y or N: ");
                    again = Console.ReadLine().Trim().ToUpper();
                }
            }

            Console.WriteLine();
            Console.WriteLine("Thank you for using the Outdoor Activity Planner.");
            Console.WriteLine("Weather data provider: Open-Meteo");
        }
    }
}