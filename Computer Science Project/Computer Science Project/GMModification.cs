using System;
using System.Collections.Generic;
using System.Text;
using NetCord.Services.Commands;

namespace Computer_Science_Project
{
    internal class GMModificationCommands : CommandModule<CommandContext>
    {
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
