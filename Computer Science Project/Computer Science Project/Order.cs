using NetCord.Services;
using NetCord.Services.Commands;
using NetCord;
using Computer_Science_Project;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Supabase.Realtime.Converters;
using NetCord.Rest;

namespace Computer_Science_Project
{
    public record OrderRecord(string UnitLocation, string StartingLocation, string OrderType, string EndLocation);
    public class OrderCommand : CommandModule<CommandContext>
    {

        [Command("order")]
        public async Task<string> OrdersHub([CommandParameter(Remainder = true)] string Orders)
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                string[] OrderList = Orders.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.RemoveEmptyEntries);

                Supabase_Connection Output = new Supabase_Connection();
                string CurrentTurn = await Output.TurnCheck();
                if (CurrentTurn == "Morning")
                {
                    return await MorningOrders(OrderList, user, guild);
                }
                else
                {
                    return await NonMorningOrders(OrderList, user, guild);
                }
            }
            catch { }
            return "ERROR: A unidentified error occurred. No orders have been submitted.";
        }
        public async Task<string> NonMorningOrders(string[] OrderList, GuildUser user, RestGuild guild)
        {
            string SingleOrderString;
            OrderRecord SingleOrder = new OrderRecord("Unit Location", "Starting Location", "Order Type", "End Location");
            Tables.Orders Single_A5_Order = new Tables.Orders();
            Tables.Orders[] Final_A5_OrderList = new Tables.Orders[OrderList.Length];
            HashSet<string> UnitLocations = new HashSet<string>();
            for (int i = 0; i < OrderList.Length; i++)
            {
                SingleOrderString = OrderList[i].ToUpper();
                // Some error checking is done before the string is manipulated into the data values.
                // Ending and Trailing spaces
                while (SingleOrderString[..1] == " ")
                {
                    SingleOrderString = SingleOrderString[1..];
                }
                while (SingleOrderString[1..] == " ")
                {
                    SingleOrderString = SingleOrderString[..1];
                }
                // Accounts for multiple spaces accidentally used
                SingleOrderString = string.Join(" ", SingleOrderString.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));

                // Unit Location is first
                SingleOrder = SingleOrder with { UnitLocation = SingleOrderString[..SingleOrderString.IndexOf(" ")] };
                SingleOrderString = SingleOrderString[(SingleOrderString.IndexOf(" ") + 1)..];
                // Then the type order
                if (SingleOrderString.Length > 1)
                {
                    SingleOrder = SingleOrder with { OrderType = SingleOrderString[..SingleOrderString.IndexOf(" ")] };
                    SingleOrderString = SingleOrderString[(SingleOrderString.IndexOf(" ") + 1)..];
                }
                else
                {
                    SingleOrder = SingleOrder with { OrderType = SingleOrderString };
                }
                // The type order changes what the Starting Location will be. Different to Unit Location on Convoys and Supports only.
                switch (SingleOrder.OrderType)
                {
                    case "H":
                        SingleOrder = SingleOrder with { StartingLocation = SingleOrder.UnitLocation, EndLocation = SingleOrder.UnitLocation };
                        break;
                    case "SH":
                        SingleOrder = SingleOrder with { StartingLocation = SingleOrderString };
                        SingleOrder = SingleOrder with { EndLocation = SingleOrder.StartingLocation };
                        break;
                    case "C":
                    case "S":
                        SingleOrder = SingleOrder with { StartingLocation = SingleOrderString[..SingleOrderString.IndexOf(" ")], EndLocation = SingleOrderString[(SingleOrderString.IndexOf(" ") + 1)..] };
                        break;
                    case "M":
                        SingleOrder = SingleOrder with { StartingLocation = SingleOrder.UnitLocation, EndLocation = SingleOrderString };
                        break;
                    default:
                        return "ERROR: Incorrect syntax at line " + (i + 1) + ". No orders have been submitted.";
                }
                // Find the unit within the database for the Unit ID. No additional catch statement needed.
                Find_Unit find_Unit = new Find_Unit(SingleOrder.UnitLocation, user, guild);
                int UnitId = await find_Unit.FindUnitId();
                if (UnitId == -1)
                {
                    return "ERROR: You do not control the unit at " + SingleOrder.UnitLocation + ". No orders have been submitted.";
                }
                // Check for dupliate orders for the same unit. If there is a duplicate, the order will be rejected.
                if (!!UnitLocations.Add(SingleOrder.UnitLocation))
                {
                    return "ERROR: Duplicate orders for the same unit at " + SingleOrder.UnitLocation + ". Please check your order list. No orders have been submitted.";
                }
                // Convert the Record into the Supabase Table Class
                Final_A5_OrderList[i] = new Tables.Orders
                {
                    SLocation = SingleOrder.StartingLocation,
                    OrderType = SingleOrder.OrderType,
                    ELocation = SingleOrder.EndLocation,
                    ULocation = SingleOrder.UnitLocation,
                    Id = UnitId
                };
            }
            Insert_Orders Output = new Insert_Orders(Final_A5_OrderList, user, guild);
            List<Tables.Orders> TransitionOutput = await Output.Orders();
            string FinalOutput = await Output.Reformat(TransitionOutput);
                if (string.IsNullOrWhiteSpace(FinalOutput))
                {
                    return "Orders Submitted!";
                }
                return "Orders Submitted! Orders not submitted due to errors: " + FinalOutput;
        }
        public async Task<string> MorningOrders(string[] OrderList, GuildUser user, RestGuild guild)
        {
            try
            {
                string SingleOrderString;
                Tables.Orders[] FullBuilds = new Tables.Orders[OrderList.Length];
                string Player = user.GetRoles(guild).OrderByDescending(role => role.Position).FirstOrDefault().Name;
                HashSet<string> UnitLocations = new HashSet<string>();
                for (int i = 0; i < OrderList.Length; i++)
                {
                    SingleOrderString = OrderList[i];
                    // Some error checking is done before the string is manipulated into the data values.

                    // Ending and Trailing spaces
                    while (SingleOrderString[..1] == " ")
                    {
                        SingleOrderString = SingleOrderString[1..];
                    }
                    while (SingleOrderString[1..] == " ")
                    {
                        SingleOrderString = SingleOrderString[..1];
                    }
                    // Accounts for multiple spaces accidentally used
                    SingleOrderString = string.Join(" ", SingleOrderString.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
                    Tables.Orders Build = new Tables.Orders();
                    Build.OrderType = SingleOrderString[..SingleOrderString.IndexOf(" ")].ToString().ToUpper();
                    Build.ULocation = SingleOrderString[(SingleOrderString.IndexOf(" ") + 1)..];
                    Build.ELocation = Build.ULocation;
                    Build.SLocation = Build.ULocation;
                    switch (Build.OrderType)
                    {
                        case "B":
                        case "BS":
                            if (!UnitLocations.Add(Build.ULocation))
                            {
                                return "ERROR: Duplicate orders for the same unit or location at " + Build.ULocation + ". Please check your order list. No orders have been submitted.";
                            }
                            break;
                        case "D":
                        case "DS":
                            Find_Unit find_Unit = new Find_Unit(Build.ULocation, user, guild);
                            if (!await find_Unit.UnitExists())
                            {
                                return "ERROR: Unit does not exist at " + Build.ULocation + ". No orders have been submitted.";
                            }
                            if (!UnitLocations.Add(Build.ULocation))
                            {
                                return "ERROR: Duplicate orders for the same unit or location at " + Build.ULocation + ". Please check your order list. No orders have been submitted.";
                            }
                            break;
                        default:
                            return "ERROR: Incorrect syntax.";
                    }
                    switch (Build.OrderType)
                    {
                        case "BS":
                            Shiny_Check BuildOutput = new Shiny_Check();
                            if (!await BuildOutput.ShinyBuild(user, guild))
                            {
                                return "ERROR: you do not have enough shinies to build another shiny unit. No orders have been submitted.";
                            }
                            if (!await BuildOutput.BuildableProvince(Build.ULocation, user, guild))
                            {
                                return "ERROR: " + Build.ULocation + " is not a buildable province. No orders have been submitted.";
                            }
                            break;
                        case "DS":
                            Shiny_Check DisbandOutput = new Shiny_Check();
                            if (!await DisbandOutput.IsShinyUnit(Build.ULocation, user, guild))
                            {
                                return "ERROR: the unit at " + Build.ULocation + " is not a shiny unit. No orders have been submitted.";
                            }
                            if (!await DisbandOutput.ShinyDisband(user, guild))
                            {
                                return "ERROR: you do not need to disband a shiny unit. No orders have been submitted.";
                            }
                            if (!await DisbandOutput.IsShinyOnlyProvince(Build.ULocation, user, guild))
                            {
                                return "ERROR: you cannot disband the shiny unit at " + Build.ULocation + " due to it being on a province where only shiny units can reside. No orders have been submitted.";
                            }
                            break;
                    }
                    FullBuilds[i] = Build;
                }
                Insert_Orders Output = new Insert_Orders(FullBuilds, user, guild);
                await Output.Orders();
                return "Builds Added!";
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
    }
}
    
