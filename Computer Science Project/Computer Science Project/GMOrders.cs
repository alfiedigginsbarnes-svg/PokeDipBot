using NetCord;
using NetCord.Services.Commands;
using System;
using System.Collections.Generic;
using System.Text;
using static Supabase.Postgrest.Constants;

namespace Computer_Science_Project
{
    public class GMOrdersCommands : CommandModule<CommandContext>
    {
        [Command("order_list")]
        public async Task<string> OrderList()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                ViewOrders Output = new ViewOrders();
                string output = await Output.OrderView(user, guild);
                var lines = output.Split('\n');
                var message = "";
                foreach (var line in lines)
                {
                    if (message.Length + line.Length + 1 > 2000)
                    {
                        await Context.Channel!.SendMessageAsync(message);
                        message = "";
                    }

                    message += line + "\n";
                }

                if (!string.IsNullOrEmpty(message))
                {
                    await Context.Channel!.SendMessageAsync(message);
                }

                return "All orders displayed.";
            }
            catch (Exception ex)
            {
                return "ERROR: Input was invalid.";
            }
        }
        [Command("wipe_order_list")]
        public async Task<string> WipeOrderList()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                DeleteOrders Output = new DeleteOrders();
                return await Output.WipeOrders(user, guild);
            }
            catch (Exception ex)
            {
                return "ERROR: Input was invalid.";
            }
        }
        [Command("AddUnits")]
        public async Task<string> AddUnits([CommandParameter(Remainder = true)] string Orders)
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                Units Output = new Units();
                return await Output.AddUnits(Orders, user, guild);
            }
            catch (Exception ex)
            {
                return "ERROR: Input was invalid.";
            }
        }
        [Command("RemoveUnits")]
        public async Task<string> RemoveUnits([CommandParameter(Remainder = true)] string Orders)
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                Units Output = new Units();
                return await Output.RemoveUnits(Orders, user, guild);
            }
            catch (Exception ex)
            {
                return "ERROR: Input was invalid.";
            }
        }
        [Command("UpdateUnits")]
        public async Task<string> UpdateUnits([CommandParameter(Remainder = true)] string Orders)
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                Units Output = new Units();
                return await Output.ModifyUnits(Orders, user, guild);
            }
            catch (Exception ex)
            {
                return "ERROR: Input was invalid.";
            }
        }
    }
}
