using NetCord;
using NetCord.Services.Commands;
using System;
using System.Collections.Generic;
using System.Text;

namespace Computer_Science_Project
{
    // France is a separate gimmick within the game, so this class will be used to store the france related commands.
    internal class FranceCommands : CommandModule<CommandContext>
    {
        // .vote Command: Allows a player to vote for another player for France.
        [Command("vote")]
        public async Task<string> France(string Orders)
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                Tables.FranceVotes France_Vote = new Tables.FranceVotes();
                France_Vote.Player = user.GetRoles(guild).OrderByDescending(role => role.Position).FirstOrDefault().Name;
                France_Vote.Vote = Orders;
                France Input = new France();
                string Output = await Input.AddVotes(France_Vote, user, guild);
                return Output;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
        [Command("view_vote")]
        public async Task<string> ViewVote()
        {
            try
            {
                var guildId = Context.Message.GuildId;
                var guild = await Context.Client.Rest.GetGuildAsync(guildId.Value);
                var user = await guild.GetUserAsync(Context.User.Id);
                France Output = new France();
                return await Output.ViewVote(user, guild);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return "ERROR: Input was invalid.";
            }
        }
    }
}
