using System;
using System.Threading;
using System.Threading.Tasks;
using Bandersnatch.Bot;
using CommonHandlers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using TgBotFramework;
using TgBotFramework.Data.EF;
using TgBotFramework.Data.EF.Models;
using ChatMemberStatus = Telegram.Bot.Types.Enums.ChatMemberStatus;

namespace Bandersnatch
{
    public class Startup
    {
        IConfiguration Configuration { get; set; }
        public Startup(IConfiguration conf)
        {
            Configuration = conf;
        }
        
        // This method gets called by the runtime. Use this method to add services to the container.
        // For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<BotSettings>(Configuration.GetSection(nameof(BandersnatchBot)));
            services.AddScoped<RemoveChannelMessages>();
            services.AddScoped<BotAddedToNewChat>();
            services.AddScoped<BotPromotedToAdmin>();
            services.AddScoped<BotWasKickedOrBlocked>();
            services.AddScoped<AddLogger>();
            services.AddScoped(typeof(GlobalExceptionHandler<>));

            services.AddDbContext<BotFrameworkContext>(x=>x.UseSqlite("Data Source=Bandersnatch.db"));
            services.AddScoped<AdminStatusService>();
            
            services.AddBotService<BandersnatchBot, BandersnatchContext>(builder => builder
                .UseLongPolling(ParallelMode.SingleThreaded, new LongPollingOptions(){ DebugOutput = true, AllowedUpdates = new UpdateType[0]})
                .UseMiddleware<AddLogger>()
                .UseMiddleware<GlobalExceptionHandler<BandersnatchContext>>()
                
                
                .SetPipeline(pipelineBuilder => pipelineBuilder
                    .UseWhen(In.GroupOrSupergroup, group => group
                        .UseWhen<RemoveChannelMessages>(On.Message))
                    
                    .MapWhen(On.MyChatMember, addedToChatBranch => addedToChatBranch
                        .MapWhen<BotAddedToNewChat>(context =>
                            context.Update.MyChatMember.NewChatMember.User.Username == context.Bot.Username &&
                            context.Update.MyChatMember.NewChatMember.Status is ChatMemberStatus.Member or
                                ChatMemberStatus.Administrator)
                        
                        .MapWhen<BotPromotedToAdmin>(context =>
                            context.Update.MyChatMember.NewChatMember.User.Username == context.Bot.Username &&
                            context.Update.MyChatMember.NewChatMember.Status is ChatMemberStatus.Administrator)
                        .Use<BotWasKickedOrBlocked>()
                    )
                )
            );
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, BotFrameworkContext db)
        {
            db.Database.EnsureCreated();
            //db.Database.Migrate();
            
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseRouting();
    
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet("/", async context => { await context.Response.WriteAsync("Hello World!"); });
            });
        }
    }

    public class AdminStatusService
    {
        public BotFrameworkContext Context { get; }
        private readonly DbSet<GroupChat> _context;

        public AdminStatusService(BotFrameworkContext context)
        {
            Context = context;
            _context = context.GroupChats;
        }

        public async Task AddChatAsync(ChatMemberUpdated chatMemberStatus)
        {
            var group = _context.Add(new GroupChat()
            {
                ChatType = chatMemberStatus.Chat.Type,
                GroupChatId = chatMemberStatus.Chat.Id,
                MemberStatus = chatMemberStatus.NewChatMember.Status,
                Name = chatMemberStatus.Chat.Title,
            });
            await Context.SaveChangesAsync();
        }

        public async Task ChangeStatusAsync(ChatMemberUpdated chatMemberStatus)
        {
            var group = new GroupChat()
            {
                ChatType = chatMemberStatus.Chat.Type,
                GroupChatId = chatMemberStatus.Chat.Id,
                MemberStatus = chatMemberStatus.NewChatMember.Status,
                Name = chatMemberStatus.Chat.Title,
            };
            _context.Update(group);
            
            await Context.SaveChangesAsync();
        }

        public async Task<ChatMemberStatus> GetCurrentStatusAsync(long chatId)
        {
            return (await _context.FindAsync(new GroupChat() { GroupChatId = chatId })).MemberStatus;
        }

        public async Task RemoveStatusAsync(long chatId)
        {
            var chat = await _context.FindAsync(new GroupChat() { GroupChatId = chatId });
            chat.MemberStatus = ChatMemberStatus.Member;
            
            await Context.SaveChangesAsync();
        }
    }

    public class AddLogger : IUpdateHandler<BandersnatchContext>
    {
        private readonly ILogger<IUpdateContext> _logger;
        public AddLogger(ILogger<IUpdateContext> logger)
        {
            _logger = logger;
        }
        public async Task HandleAsync(BandersnatchContext context, UpdateDelegate<BandersnatchContext> next, CancellationToken cancellationToken)
        {
            context.Logger = _logger;
            await next(context, cancellationToken);
        }
    }

    public class RemoveChannelMessages : IUpdateHandler<BandersnatchContext>
    {
        private readonly AdminStatusService _service;
        public RemoveChannelMessages(AdminStatusService service)
        {
            _service = service;
        }
        public async Task HandleAsync(BandersnatchContext context, UpdateDelegate<BandersnatchContext> next, CancellationToken cancellationToken)
        {
            var message = context.Update.Message;
            if (message == null)
                return;

            var status = await _service.GetCurrentStatusAsync(message.Chat.Id);
            
            if (status == ChatMemberStatus.Administrator && message.From?.Id == 777000)
            {
                try
                {
                    await context.Client.DeleteMessage(message.Chat, message.MessageId, cancellationToken);
                }
                catch (Exception e)
                {
                    await _service.RemoveStatusAsync(message.Chat.Id);
                }
            }
        }
    }

    public class BotWasKickedOrBlocked : IUpdateHandler<BandersnatchContext>
    {
        private readonly AdminStatusService _service;
        public BotWasKickedOrBlocked(AdminStatusService service)
        {
            _service = service;
        }
        public async Task HandleAsync(BandersnatchContext context, UpdateDelegate<BandersnatchContext> next, CancellationToken cancellationToken)
        {
            await _service.ChangeStatusAsync(context.Update.MyChatMember);
            context.Logger.LogInformation($"Bot was kicked from: {JsonConvert.SerializeObject(context.Update.MyChatMember)}");
        }
    }

    public class BotPromotedToAdmin : IUpdateHandler<BandersnatchContext>
    {
        private readonly AdminStatusService _service;

        public BotPromotedToAdmin(AdminStatusService service)
        {
            _service = service;
        }

        public async Task HandleAsync(BandersnatchContext context, UpdateDelegate<BandersnatchContext> next, CancellationToken cancellationToken)
        {
            await _service.ChangeStatusAsync(context.Update.MyChatMember);
            context.Logger.LogInformation($"Promoted to admin in chat: {JsonConvert.SerializeObject(context.Update.MyChatMember)}");
        }
    }

    public class BotAddedToNewChat : IUpdateHandler<BandersnatchContext>
    {
        private readonly AdminStatusService _service;

        public BotAddedToNewChat(AdminStatusService service)
        {
            _service = service;
        }
        public async Task HandleAsync(BandersnatchContext context, UpdateDelegate<BandersnatchContext> next, CancellationToken cancellationToken)
        {
            await _service.AddChatAsync(context.Update.MyChatMember);
            context.Logger.LogInformation($"Added to chat: {JsonConvert.SerializeObject(context.Update.MyChatMember)}");
        }
    }
}