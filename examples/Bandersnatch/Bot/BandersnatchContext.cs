using Microsoft.Extensions.Logging;
using TgBotFramework;
using TgBotFramework.Stages;

namespace Bandersnatch.Bot
{
    public class BandersnatchContext : BaseUpdateContext, IStageContext
    {
        public IUserState UserState { get; set; }
        public ILogger<IUpdateContext> Logger { get; set; }
    }
}