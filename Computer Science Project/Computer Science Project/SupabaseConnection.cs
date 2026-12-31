using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetCord;
using NetCord.Gateway;
using NetCord.Rest;
using Computer_Science_Project;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reactive;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using static Supabase.Postgrest.Constants;
// This Class is for all subroutines related to the Supabase database and their connection with it.
// Order of subroutines will be created once project is complete

namespace Computer_Science_Project
{
    internal class Supabase_Connection
    {
        protected Supabase.Client supabase;
        public Supabase_Connection()
        {
            var url = Environment.GetEnvironmentVariable("SUPABASE_URL");
            var key = Environment.GetEnvironmentVariable("SUPABASE_KEY");
            var options = new Supabase.SupabaseOptions
            {
                AutoConnectRealtime = true
            };
            supabase = new Supabase.Client(url, key, options);
        }
        // Setup: Initializes connection with supabase.
        public async Task Setup()
        {
            await supabase.InitializeAsync();
        }
        // HasRole: Checks if a user has a specific role in the Discord server.
        protected static bool HasRole(GuildUser user, RestGuild guild, string roleName)
        {
            return user.GetRoles(guild).Any(role =>
                role.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase));
        }
        // PlayerRoleFinder: Finds the highest role of a user in the Discord server. This will always be the role stating the player's type.
        public async Task<string> PlayerRoleFinder(GuildUser user, RestGuild guild)
        {
            return user.GetRoles(guild).OrderByDescending(role => role.Position).FirstOrDefault().Name;
        }
        // PlayerRoleAuth: Checks if a user has the correct role to issue orders for a specific unit location.
        public async Task<bool> PlayerRoleAuth(GuildUser user, RestGuild guild, string UnitLocation)
        {
            string PlayerRole = await PlayerRoleFinder(user, guild);
            var column = await supabase.From<Tables.Units>().Where(x => x.CLocation == UnitLocation && x.Player == PlayerRole).Get();
            return column.Models.Any();
        }
        // ChaosCheck: Checks if the Chaos is currently open in the game.
        public async Task<bool> ChaosCheck()
        {
            try
            {
                var column = await supabase.From<Tables.GameInfoAndOther>().Get();
                Tables.GameInfoAndOther GameInfo = column.Models.FirstOrDefault();
                if (GameInfo == null)
                {
                    return false;
                }
                bool ChaosOpen = GameInfo.ChaosOpen;
                if (ChaosOpen)
                {
                    return true;
                }
            }
            catch {}
            return false;
        }
        // TurnCheck: Checks the current turn in the game.
        public async Task<string> TurnCheck()
        {
            try
            {
                var column = await supabase.From<Tables.GameInfoAndOther>().Get();
                Tables.GameInfoAndOther GameInfo = column.Models.FirstOrDefault();
                if (GameInfo == null)
                {
                    return "error: no turn in database";
                }
                string CurrentTurn = GameInfo.Turn;
                return CurrentTurn;
            }
            catch { }
            return "error: no turn in database";
        }
        // Reformat: Reformats the orders from the database into a readable format for output.
        public async Task<string> Reformat(List<Tables.Orders> Orders)
        {
            Tables.Orders UnFormattedOrder = new();
            List<string> FormattedOrders = new();
            string CurrentFormattedOrder = "";
            for (int i = 0; i < Orders.Count; i++)
            {
                UnFormattedOrder = Orders[i];
                switch (UnFormattedOrder.OrderType)
                {
                    case "H":
                        CurrentFormattedOrder = UnFormattedOrder.ULocation + " Holds";
                        break;
                    case "SH":
                        CurrentFormattedOrder = UnFormattedOrder.ULocation + " Supports " + UnFormattedOrder.ELocation + " Hold";
                        break;
                    case "C":
                        CurrentFormattedOrder = UnFormattedOrder.ULocation + " Convoys " + UnFormattedOrder.SLocation + " To " + UnFormattedOrder.ELocation;
                        break;
                    case "S":
                        CurrentFormattedOrder = UnFormattedOrder.ULocation + " Supports " + UnFormattedOrder.SLocation + " To " + UnFormattedOrder.ELocation;
                        break;
                    case "M":
                        CurrentFormattedOrder = UnFormattedOrder.ULocation + " Moves to " + UnFormattedOrder.ELocation;
                        break;
                    case "B":
                        CurrentFormattedOrder = "Normal Build at " + UnFormattedOrder.ULocation;
                        break;
                    case "BS":
                        CurrentFormattedOrder = "Shiny Build at " + UnFormattedOrder.ULocation;
                        break;
                    case "D":
                        CurrentFormattedOrder = "Disband at " + UnFormattedOrder.ULocation;
                        break;
                    case "DS":
                        CurrentFormattedOrder = "De-shinying the unit at " + UnFormattedOrder.ULocation;
                        break;
                }
                FormattedOrders.Add(CurrentFormattedOrder);
            }
            return string.Join("\n", FormattedOrders);
        }
    }
    // Insert Orders: A subclass of Supabase_Connection that handles inserting orders into the database.
    internal class Insert_Orders(Tables.Orders[] models, GuildUser user, RestGuild guild) : Supabase_Connection
    {
        // Orders: Main subroutine within the class that handles inserting orders into the database. Checks roles and removes duplicates before inserting.
        public async Task<List<Tables.Orders>> Orders()
        {
            List<Tables.Orders> ErrorOrders = new();
            await Setup();
            for (int i = 0; i < models.Length; i++)
            {
                bool GoodToGo = await PlayerRoleAuth(user, guild, models[i].ULocation);
                if (GoodToGo)
                {
                    await RemoveDupes(models[i]);
                    await supabase.From<Tables.Orders>().Insert(models[i]);
                }
                else
                {
                    ErrorOrders.Add(models[i]);
                }
            }
            return ErrorOrders;
        }
        // RemoveDupes: Removes any duplicate orders for the same unit location before inserting new orders, allows for order overwriting and ensures that a unit cannot have more than one unit at a time.
        public async Task RemoveDupes(Tables.Orders Order)
        {
            await supabase.From<Tables.Orders>().Where(x => x.ULocation == Order.ULocation).Delete();
        }
    }
    // Find Unit: A subclass of Supabase_Connection that handles finding information about units using various criteria.
    internal class Find_Unit(string UnitLocation, GuildUser user, RestGuild guild) : Supabase_Connection
    {
        // FindUnitId: Finds the ID of a unit based on its location and the player's role. Returns -1 if the unit is not found.
        public async Task<int> FindUnitId()
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Units>().Where(x => x.CLocation == UnitLocation && x.Player == Player).Get();
                Tables.Units Unit = column.Models.FirstOrDefault();
                return Unit.Id;
            }
            catch
            { }
            return -1;
        }
        // UnitExists: Checks if a unit exists at a specific location for that player.
        public async Task<bool> UnitExists()
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Units>().Where(x => x.CLocation == UnitLocation && x.Player == Player).Get();
                return column.Models.Any();
            }
            catch
            { }
            return false;
        }
    }
    // Shiny_Check: A subclass of Supabase_Connection that handles shiny units and shiny only provinces, as well as determining if a player can build or disband shiny units.
    internal class Shiny_Check : Supabase_Connection
    {
        // IsShinyUnit: Checks if a unit at a specific location for a player is shiny.
        public async Task<bool> IsShinyUnit(string UnitLocation, GuildUser user, RestGuild guild)
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Units>().Where(x => x.CLocation == UnitLocation && x.Player == Player).Get();
                Tables.Units Unit = column.Models.FirstOrDefault();
                return Unit.Shiny;
            }
            catch
            { }
            return false;
        }
        // IsShinyOnlyProvince: Checks if a province is designated as shiny only.
        public async Task<bool> IsShinyOnlyProvince(string Province, GuildUser user, RestGuild guild)
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Provinces>().Where(x => x.Province == Province).Get();
                Tables.Provinces ProvinceData = column.Models.FirstOrDefault();
                return ProvinceData.ShinyOnly;
            }
            catch
            { }
            return false;
        }
        // ShinyDisband: Determines if a player needs to disband a shiny unit based on their current shiny units and score.
        public async Task<bool> ShinyDisband(GuildUser user, RestGuild guild)
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Players>().Where(x => x.Id == Player).Get();
                Tables.Players PlayerData = column.Models.FirstOrDefault();
                if (PlayerData.ShinyUnits > 2 && PlayerData.Score < 3)
                {
                    return true;
                }
                else if (PlayerData.ShinyUnits > PlayerData.Score / 2)
                {
                    return true;
                }
            }
            catch
            { }
            return false;
        }
        // ShinyBuild: Determines if a player can build a shiny unit based on their current shiny units and score.
        public async Task<bool> ShinyBuild(GuildUser user, RestGuild guild)
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Players>().Where(x => x.Id == Player).Get();
                Tables.Players PlayerData = column.Models.FirstOrDefault();
                if (PlayerData.ShinyUnits < 2 && PlayerData.Score > 2)
                {
                    return true;
                }
                else if (PlayerData.ShinyUnits < PlayerData.Score / 2)
                {
                    return true;
                }
            }
            catch
            { }
            return false;
        }
        // EmptyProvince: Checks if a province is empty of units.
        public async Task<bool> EmptyProvince(string Province)
        {
            await Setup();
            try
            {
                var column = await supabase.From<Tables.Units>().Where(x => x.CLocation == Province).Get();
                return !column.Models.Any();
            }
            catch
            { }
            return false;
        }
        // BuildableProvince: Checks if a province is buildable for a player based on ownership and emptiness.
        public async Task<bool> BuildableProvince(string Province, GuildUser user, RestGuild guild)
        {
            await Setup();
            string Player = await PlayerRoleFinder(user, guild);
            try
            {
                var column = await supabase.From<Tables.Provinces>().Where(x => x.Owner == Player && x.Province == Province && x.Type == (Player + " Home Center")).Get();
                bool Empty = await EmptyProvince(Province);
                return (column.Models.Any() && Empty);
            }
            catch
            { }
            return false;
        }
    }
    // ViewOrders: A subclass of Supabase_Connection that handles viewing orders from the Orders database table.
    internal class ViewOrders() : Supabase_Connection
    {
        // OrderView: Retrieves and formats all or a player's current orders from the Orders table.
        public async Task<string> OrderView(GuildUser user, RestGuild guild)
        {
            if (HasRole(user, guild, "Player"))
            {
                await Setup();
                string Player = await PlayerRoleFinder(user, guild);
                try
                {
                    var column = await supabase.From<Tables.Orders>().Where(x => x.UnitRef.Player == Player).Get();
                    List<Tables.Orders> Orders = column.Models;
                    if (!Orders.Any())
                    {
                        return "No orders found for player: " + Player;
                    }
                    string Output = await Reformat(Orders);
                    return Output;
                }
                catch
                { }
                return "ERROR: Could not retrieve orders.";
            }
            else if (HasRole(user, guild, "GM"))
            {
                await Setup();
                try
                {
                    var column = await supabase.From<Tables.Orders>().Get();
                    List<Tables.Orders> Orders = column.Models;
                    if (!Orders.Any())
                    {
                        return "No orders found.";
                    }
                    string Output = await Reformat(Orders);
                    return Output;
                }
                catch
                { }
                return "ERROR: Could not retrieve orders.";
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
    }
    // DeleteOrders: A subclass of Supabase_Connection that handles deleting orders from the Orders database table.
    internal class DeleteOrders() : Supabase_Connection
    {
        // WipePlayerOrders: Deletes all or a specific player's orders from the Orders table in the database.
        public async Task<string> WipeOrders(GuildUser user, RestGuild guild)
        {
            if (HasRole(user, guild, "Player"))
            {
                await Setup();
                try
                {
                    string Player = await PlayerRoleFinder(user, guild);
                    await supabase.From<Tables.Orders>().Where(x => x.UnitRef.Player == Player).Delete();
                    return "All of your orders have been wiped.";
                }
                catch
                { }
                return "ERROR: Could not wipe orders.";
            }
            else if (HasRole(user, guild, "GM"))
            {
                await Setup();
                try
                {
                    await supabase.From<Tables.Orders>().Delete();
                    return "All orders have been wiped.";
                }
                catch
                { }
                return "ERROR: Could not wipe orders.";
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
    }


    // France: A subclass of Supabase_Connection that handles connections to the FranceVotes and France database tables.
    internal class France() : Supabase_Connection
    {
        // AddVotes: Adds a vote to the FranceVotes table in the database. If a vote already exists for the player, it updates the existing vote.
        public async Task<string> AddVotes(Tables.FranceVotes Votes, GuildUser user, RestGuild guild)
        {
            if (HasRole(user, guild, "Player"))
            {
                await Setup();
                try
                {
                    await supabase.From<Tables.FranceVotes>().Where(x => x.Player == Votes.Player).Set(x => x.Vote, Votes.Vote).Update();
                    return "Vote Submitted!";
                }
                catch
                { }
                return "An error occurred while submitting your vote. Please try again.";
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
        // ViewVote: Retrieves and formats a player's current vote from the FranceVotes table for display.
        public async Task<string> ViewVote(GuildUser user, RestGuild guild)
        {
            if (HasRole(user, guild, "Player"))
            {
                await Setup();
                try
                {
                    string Player = await PlayerRoleFinder(user, guild);
                    var column = await supabase.From<Tables.FranceVotes>().Where(x => x.Player == Player).Get();
                    Tables.FranceVotes Vote = column.Models.FirstOrDefault();
                    string Output = "";
                    Output += Vote.Player + " voted for " + Vote.Vote + "\n";
                    return Output;
                }
                catch
                { }
                return "ERROR: Could not retrieve votes.";
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
    }
    // Units: A subclass of Supabase_Connection that handles units and the Units database table.
    internal class Units() : Supabase_Connection
    {
        // UnitList: Converts a string of unit information into an array of Units objects.
        public async Task<Tables.Units[]> UnitList(string UnitList)
        {
            string[] SplitUnitList = UnitList.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Tables.Units[] FinalUnitList = new Tables.Units[SplitUnitList.Length];
            string[] CurrentUnit = new string[1];
            for (int i = 0; i < SplitUnitList.Length; i++)
            {
                Tables.Units ConvertedUnit = new Tables.Units();
                CurrentUnit = SplitUnitList[i].Split(" ", StringSplitOptions.RemoveEmptyEntries);
                ConvertedUnit.CLocation = CurrentUnit[0];
                ConvertedUnit.Player = CurrentUnit[1];
                FinalUnitList[i] = ConvertedUnit;
            }
            return FinalUnitList;
        }
        // AddUnits: Adds units to the Units table in the database.
        public async Task<string> AddUnits(string Units, GuildUser user, RestGuild guild)
        {
            await Setup();
            if (HasRole(user, guild, "GM"))
            {
                Tables.Units[] Output = await UnitList(Units);
                await supabase.From<Tables.Units>().Insert(Output);
                return "Units have been added.";
            }
            else
            {
                return "ERROR - You are unable to use this command.";
            }
        }
        // RemoveUnits: Removes units from the Units table in the database.
        public async Task<string> RemoveUnits(string Units, GuildUser user, RestGuild guild)
        {
            await Setup();
            if (HasRole(user, guild, "GM"))
            {
                Tables.Units[] Output = await UnitList(Units);
                for (int i = 0; i < Output.Length; i++)
                {
                    await supabase.From<Tables.Units>().Delete(Output[i]);
                }
                return "Units have been removed.";
            }
            else
            {
                return "ERROR - You are unable to use this command.";
            }
        }
        // ModifyUnits: Modifies the location of units in the Units table in the database.
        public async Task<string> ModifyUnits(string Units, GuildUser user, RestGuild guild)
        {
            await Setup();
            if (HasRole(user, guild, "GM"))
            {
                string[] SplitUnitList = Units.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < SplitUnitList.Length; i++)
                {
                    string[] SplitUpdate = SplitUnitList[i].Split(" ", StringSplitOptions.RemoveEmptyEntries);
                    string start = SplitUpdate[0];
                    string end = SplitUpdate[1];
                    await supabase.From<Tables.Units>().Where(x => x.CLocation == start).Set(x => x.CLocation, end).Update();
                }
                return "Units have been modified.";
            }
            else
            {
                return "ERROR - You are unable to use this command.";
            }
        }
    }
    internal class InfoOutput() : Supabase_Connection
    {
        public async Task<string> ProvinceInfo(GuildUser user, RestGuild guild, string Province)
        {
            await Setup();
            if (HasRole(user, guild, "Player"))
            {
                try
                {
                    var column = await supabase.From<Tables.Provinces>().Where(p => p.Province == Province).Get();
                    Tables.Provinces ProvinceInfo = column.Models.FirstOrDefault();
                    var column2 = await supabase.From<Tables.Units>().Where(u => u.CLocation == Province).Get();
                    Tables.Units Unit = column2.Models.FirstOrDefault();
                    var column3 = await supabase.From<Tables.ProvincesBorders>().Where(pb => pb.Province1 == Province || pb.Province2 == Province).Get();
                    Tables.ProvincesBorders[] Borders = column3.Models.ToArray();
                    string Borderlist = "";
                    foreach (var border in Borders)
                    {
                        if (border.Province1 == Province)
                        {
                            Borderlist += border.Province2 + (border.RedBorder != false ? "(shiny)" : "(normal)") + ",\n";
                        }
                        else
                        {
                            Borderlist += border.Province1 + (border.RedBorder != false ? "(shiny)" : "(normal)") + ",\n";
                        }
                    }
                    string Output = "# Info for Province " + ProvinceInfo.Province + "\n**Owner:** " + ProvinceInfo.Owner + "\n**Type:** " + ProvinceInfo.Type + "\n**Shiny Only:** " + ProvinceInfo.ShinyOnly;
                    Output += "\n**Unit In Province:** " + (Unit != null ? Unit.Player + " unit" : "None");
                    Output += "\n**Bordered with:** " + (Borderlist != "" ? Borderlist.TrimEnd(',', ' ') : "None");
                    return Output;
                }
                catch
                {
                    return "ERROR: Could not retrieve province information.";
                }
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
        public async Task<string> PlayerInfo(GuildUser user, RestGuild guild)
        {
            await Setup();
            if (HasRole(user, guild, "Player"))
            {
                try
                {
                    string Player = await PlayerRoleFinder(user, guild);
                    var column = await supabase.From<Tables.Players>().Where(p => p.Id == Player).Get();
                    Tables.Players PlayerInfo = column.Models.FirstOrDefault();
                    string Differential = await CalculateDifferential(PlayerInfo.Score, PlayerInfo.Units);
                    string Output = "# Info for Player " + PlayerInfo.Id + "\n**Current Score:** " + PlayerInfo.Score + "\n**Current Units:** " + PlayerInfo.Units + "(" + Differential + ")";
                    return Output;
                }
                catch
                {
                    return "ERROR: Could not retrieve player information.";
                }
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
        public async Task<string> Leaderboard(GuildUser user, RestGuild guild)
        {
            await Setup();
            if (HasRole(user, guild, "Player"))
            {
                try
                {
                    var column = await supabase.From<Tables.Players>().Order(x => x.Score, Ordering.Descending).Get();
                    Tables.Players[] PlayerInfo = column.Models.ToArray();
                    int CenterDiff = 0;
                    string Differential = "";
                    string Output = "# Leaderboard:\n";
                    foreach (var player in PlayerInfo)
                    {
                        Differential = await CalculateDifferential(player.Score, player.Units);
                        Output += "**" + player.Id + "**: " + player.Score + " centres (" + Differential + ")\n";
                    }
                    return Output;
                }
                catch
                {
                    return "ERROR: Could not retrieve player information.";
                }
            }
            else
            {
                return "ERROR: You do not have the permissions to run this command.";
            }
        }
        public async Task<string> CalculateDifferential(int score, int Units)
        {
            int CenterDiff = score - Units;
            string Differential;
            if (CenterDiff > 0)
            {
                Differential = "+" + CenterDiff.ToString();
            }
            else
            {
                Differential = CenterDiff.ToString();
            }
            Differential = CenterDiff.ToString();
            return Differential;
        }
    }
}