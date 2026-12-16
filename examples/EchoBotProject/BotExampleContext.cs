using System;
using System.Net.Http;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using TgBotFramework;
using TgBotFramework.Stages;

namespace EchoBotProject
{
    public class BotExampleContext : BaseUpdateContext, IStageContext
    {
        public UserPrivateInfo Info { get; set; }
        public IUserState UserState { get; set; }
    }

    public class UserPrivateInfo
    {
        public string Firstname { get; set; }
        public string Lastname { get; set; }
        public string Email { get; set; }
    }
}