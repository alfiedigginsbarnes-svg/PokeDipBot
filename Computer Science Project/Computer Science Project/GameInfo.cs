using NetCord.Services.Commands;
using System;
using System.Collections.Generic;
using System.Text;

namespace Computer_Science_Project
{
    internal class GameInfoCommands : CommandModule<CommandContext>
    {
        [Command("province_info")]
        public async Task<string> ProvinceInfo(string Province)
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                InfoOutput Output = new InfoOutput();
                return await Output.ProvinceInfo(user, guild, Province);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
        [Command("player_info")]
        public async Task<string> PlayerInfo()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                InfoOutput Output = new InfoOutput();
                return await Output.PlayerInfo(user, guild);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
        [Command("leaderboard")]
        public async Task<string> Leaderboard()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                InfoOutput Output = new InfoOutput();
                return await Output.Leaderboard(user, guild);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
    }
}
