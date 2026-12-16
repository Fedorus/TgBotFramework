using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using TgBotFramework;
using TgBotFramework.Attributes;
using TgBotFramework.WrapperExtensions;

namespace EchoBotProject.Commands
{
    [Command("/state")]
    public class ReturnState : CommandBase<BotExampleContext>
    {
        public override async Task HandleAsync(BotExampleContext context, UpdateDelegate<BotExampleContext> next, string[] args, CancellationToken cancellationToken)
        {
            var stateText = $"Your stage: {context.UserState.Stage}\n" +
                            $"Your step: {context.UserState.Step}";
            await context.Client.SendMessage(context.Update.GetChat(), stateText, cancellationToken: cancellationToken);
        }
    }
}