using System;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using TgBotFramework;
using TgBotFramework.Attributes;
using TgBotFramework.Stages;
using TgBotFramework.WrapperExtensions;

namespace EchoBotProject.States
{
    [Stage(Stage = "game")]
    public class GameState<TContext> : BasicStage<TContext> where TContext : IStageContext 
    {
        public override async Task HandleAsync(TContext context, UpdateDelegate<TContext> next, CancellationToken cancellationToken)
        {
            if (context.Update.Message?.Text != null && context.Update.Message.Text == "/exit")
            {
                await context.Client.SendMessage(context.Update.GetChat(), "Okay, you got out, lets play ping-pong with counter", cancellationToken: cancellationToken);
                await Exit(context);
            }
            else
            {
                await context.Client.SendMessage(context.Update.GetChat(), "Cmon, find EXIT", cancellationToken: cancellationToken);
            }
        }
    }
}