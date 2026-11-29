using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Application.Admin;
using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Application.Conversations;
using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Application.Indexing;
using CarbonIT.Helpdesk.Infrastructure.Admin;
using CarbonIT.Helpdesk.Infrastructure.Answering;
using CarbonIT.Helpdesk.Infrastructure.Indexing;
using CarbonIT.Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pgvector.EntityFrameworkCore;

namespace CarbonIT.Helpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();

        services.AddOptions<LlmOptions>().Configure(options =>
        {
            options.ApiKey = configuration["LLM_API_KEY"] ?? "";
            options.BaseUrl = configuration["LLM_BASE_URL"] ?? "";
            options.ChatModel = configuration["LLM_CHAT_MODEL"] ?? "";
            options.EmbeddingBaseUrl = configuration["LLM_EMBEDDING_BASE_URL"] ?? "";
            options.EmbeddingModel = configuration["LLM_EMBEDDING_MODEL"] ?? "";
        });

        services.AddSingleton(new EmbeddingCredentials
        {
            ApiKey = configuration["LLM_EMBEDDING_API_KEY"] ?? "",
        });

        var credentials = new LlmCredentials
        {
            ApiKey = configuration["LLM_API_KEY"] ?? "",
        };
        var keyFile = configuration["Llm:KeyFile"];
        if (!string.IsNullOrWhiteSpace(keyFile) && File.Exists(keyFile))
        {
            var stored = File.ReadAllText(keyFile).Trim();
            if (stored.Length > 0)
            {
                credentials.ApiKey = stored;
            }
        }

        services.AddSingleton(credentials);

        var connectionString = configuration.GetConnectionString("Helpdesk");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<HelpdeskDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql => npgsql.UseVector()));
            services.AddScoped<IConversationRepository, ConversationRepository>();
            services.AddScoped<OpenConversation>();
            services.AddScoped<AskQuestion>();
            services.AddScoped<RateAnswer>();
            services.AddScoped<GetConversation>();

            var root = configuration["Sources:Root"];
            if (string.IsNullOrWhiteSpace(root))
            {
                root = AppContext.BaseDirectory;
            }

            var registry = configuration["Sources:Registry"];
            if (string.IsNullOrWhiteSpace(registry))
            {
                registry = Path.Combine(root, "resources.md");
            }

            services.AddSingleton(new SourcePathResolver(root));
            services.AddSingleton<ISourceCatalog>(_ => new FileSourceCatalog(registry));
            services.AddHttpClient<ISourceTextReader, SourceTextReader>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("CarbonIT-Helpdesk/1.0");
            });
            var fakeEmbeddings = string.Equals(configuration["Embeddings:Mode"], "fake", StringComparison.OrdinalIgnoreCase);
            if (fakeEmbeddings)
            {
                services.AddSingleton<IEmbedder, FakeEmbedder>();
            }
            else
            {
                services.AddHttpClient<IEmbedder, LiveEmbedder>();
            }

            services.AddScoped<IChunkSearch>(provider => new ChunkSearch(
                provider.GetRequiredService<HelpdeskDbContext>(),
                provider.GetRequiredService<IEmbedder>(),
                useVector: !fakeEmbeddings));
            var chatReady = !string.IsNullOrWhiteSpace(configuration["LLM_BASE_URL"])
                && !string.IsNullOrWhiteSpace(configuration["LLM_CHAT_MODEL"]);
            if (chatReady)
            {
                services.AddHttpClient<IAnswerComposer, LiveAnswerComposer>();
            }
            else
            {
                services.AddSingleton<IAnswerComposer, PassageAnswerComposer>();
            }

            services.AddScoped<IIncentiveCardRepository, IncentiveCardRepository>();
            services.AddScoped<IApprovedIncentiveCard, ApprovedIncentiveCardReader>();
            services.AddScoped<RefreshIncentiveCard>();
            services.AddScoped<ApproveIncentiveCard>();
            services.AddScoped<IDeskAnswerer, DeskAnswerer>();
            services.AddScoped<IKnowledgeIndex, KnowledgeIndex>();
            services.AddScoped<IndexSources>();
            services.AddScoped<ListSources>();
            services.AddSingleton<IAdminSession, AdminSession>();
            services.AddSingleton<IAdminLogin, AdminLogin>();
            services.AddScoped<IAdminLog, AdminLog>();
            services.AddScoped<IQuestionReport, QuestionReport>();
            services.AddScoped<TopicReport>();
            services.AddScoped<IReactionList, ReactionList>();
            services.AddScoped<ReactionReport>();
            services.AddScoped<IQuestionList, QuestionList>();
            services.AddScoped<QuestionSheet>();
            services.AddSingleton<ILlmKeyStore, FileLlmKeyStore>();
            services.AddScoped<UpdateLlmKey>();
            services.AddHostedService<DatabaseMigrationHostedService>();
        }

        return services;
    }
}
