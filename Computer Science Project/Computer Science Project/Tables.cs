using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Computer_Science_Project
{
    internal class Tables
    {
        // Full list of Tables in the database, with their columns and references to other tables.
        // Note: Supabase references automatically link to the referenced table's primary key, so a second reference for the same table is not needed.
        // Listed Alphabetically by table name:
        // France
        // France Votes
        // Game Info and Other
        // Orders
        // Players
        // Provinces
        // Provinces Borders
        // Server Links
        // Units
        // Weather
        [Table("France")]
        public class France : BaseModel
        {
            [PrimaryKey("France Location", true)]
            public string FLocation { get; set; }
            [Column("Current Owner")]
            public string Owner { get; set; }
            [Column("Current Score")]
            public int Score { get; set; }
            [Column("Current Score Decrease")]
            public int ScoreDecrease { get; set; }
            [Reference(typeof(Provinces))]
            public Provinces ProvinceRef { get; set; }
        }

        [Table("France Votes")]
        public class FranceVotes : BaseModel
        {
            [PrimaryKey("Player", true)]
            public string Player { get; set; }
            [Column("Vote")]
            public string Vote { get; set; }
            [Reference(typeof(Players))]
            public Players PlayerRef { get; set; }
        }

        [Table("Game Info and Other")]
        public class GameInfoAndOther : BaseModel
        {
            [PrimaryKey("Current Turn", false)]
            public string Turn { get; set; }
            [PrimaryKey("Current Day", false)]
            public int CurrentDay { get; set; }
            [Column("Chaos Open?")]
            public bool ChaosOpen { get; set; }
        }

        [Table("Orders")]
        public class Orders : BaseModel
        {
            [Column("Starting Location")]
            public string SLocation { get; set; }
            [Column("Order Type")]
            public string OrderType { get; set; }
            [Column("End Location")]
            public string ELocation { get; set; }
            [PrimaryKey("Unit ID", false)]
            public int Id { get; set; }
            [Column("Unit Location")]
            public string ULocation { get; set; }
            [Reference(typeof(Units))]
            public Units UnitRef { get; set; }
            [Reference(typeof(Provinces))]
            public Provinces ProvinceRef { get; set; }
        }

        [Table("Players")]
        public class Players : BaseModel
        {
            [PrimaryKey("Player", true)]
            public string Id { get; set; }
            [Column("Current Score")]
            public int Score { get; set; }
            [Column("Current Units")]
            public int Units { get; set; }
            [Column("Shiny Units")]
            public int ShinyUnits { get; set; }
        }

        [Table("Provinces")]
        public class Provinces : BaseModel
        {
            [PrimaryKey("Province", true)]
            public string Province { get; set; }
            [Column("Supply Center Type")]
            public string Type { get; set; }
            [Column("Current Occupier")]
            public string Owner { get; set; }
            [Column("Weather Area")]
            public string WeatherArea { get; set; }
            [Column("Shiny Only")]
            public bool ShinyOnly { get; set; }
            [Reference(typeof(Weather))]
            public Weather WeatherRef { get; set; }
            [Reference(typeof(Players))]
            public Players PlayerRef { get; set; }
        }

        [Table("Provinces Borders")]
        public class ProvincesBorders : BaseModel
        {
            [PrimaryKey("Border ID", false)]
            public string BorderId { get; set; }
            [Column("Province 1")]
            public string Province1 { get; set; }
            [Column("Province 2")]
            public string Province2 { get; set; }
            [Column("Red Border?")]
            public bool RedBorder { get; set; } 
            [Reference(typeof(Provinces))]
            public Provinces ProvinceRef { get; set; }
        }

        [Table("Server Links")]
        public class ServerLinks : BaseModel
        {
            [PrimaryKey("Channel Name", true)]
            public string ChannelName { get; set; }
            [Column("Channel Link")]
            public string ChannelLink { get; set; }
        }

        [Table("Units")]
        public class Units : BaseModel
        {
            [PrimaryKey("Unit ID", true)]
            public int Id { get; set; }
            [Column("Unit Owner")]
            public string Player { get; set; }
            [Reference(typeof(Players))]
            public Players PlayerRef { get; set; }
            [Column("Unit Type")]
            public string UnitType { get; set; }
            [Column("Shiny?")]
            public bool Shiny { get; set; }
            [Column("Current Location")]
            public string CLocation { get; set; }
            [Reference(typeof(Provinces))]
            public Provinces ProvinceRef { get; set; }
        }

        [Table("Weather")]
        public class Weather : BaseModel
        {
            [PrimaryKey("Weather Area", true)]
            public string Area { get; set; }
            [Column("Current Weather")]
            public string CurrentWeather { get; set; }
            [Column("Next Weather")]
            public string NextWeather { get; set; }
        }
    }
}
