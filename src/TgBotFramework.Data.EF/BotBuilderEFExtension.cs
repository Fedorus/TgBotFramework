using System;
using Microsoft.Extensions.DependencyInjection;
using TgBotFramework.Stages;

namespace TgBotFramework.Data.EF
{
    public static class BotBuilderEfExtension
    {
        // ReSharper disable once InconsistentNaming
        public static IBotFrameworkBuilder<TContext> UseEF<TContext, TDbContext>(this IBotFrameworkBuilder<TContext> builder, StateStrategy strategy) 
            where TContext : IStageContext
            where TDbContext : BotFrameworkContext
        {
            builder.Services.AddScoped<UserStageManager>();

            switch (strategy)
            {
                case StateStrategy.PerUser:
                    builder.Services.AddScoped<UserStateMapperMiddleware<TContext>>();
                    builder.Services.AddScoped<EFLogger<TContext>>();
                    builder.Pipeline.Use<EFLogger<TContext>>();
                    builder.Pipeline.Use<UserStateMapperMiddleware<TContext>>();
                    break;
                case StateStrategy.PerChat:
                case StateStrategy.PerUserPerChat:
                default:
                    throw new NotImplementedException("This strategy wasn't implemented");
            }

            return builder;
        }

        public static IBotFrameworkBuilder<TContext> FullFunctionality<TContext, TDbContext>(
            this IBotFrameworkBuilder<TContext> builder)
            where TContext : IUpdateContext
            where TDbContext : BotFrameworkContext
        {
            return builder;
        }
    }
}