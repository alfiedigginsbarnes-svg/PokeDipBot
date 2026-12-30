using NetCord.Services.Commands;
using System;
using System.Collections.Generic;
using System.Text;

namespace Computer_Science_Project
{
    public class ViewOrdersCommand : CommandModule<CommandContext>
    {
        // .view_orders Command: Allows a player to view their current orders. Works for both moves and builds/disbands.
        [Command("view_orders")]
        public async Task<string> ViewOrders()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                ViewOrders Output = new ViewOrders();
                return await Output.OrderView(user, guild);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
        [Command("wipe_orders")]
        public async Task<string> WipeOrders()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                DeleteOrders Output = new DeleteOrders();
                await Output.WipeOrders(user, guild);
                return "Orders Wiped!";
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
    }
}
