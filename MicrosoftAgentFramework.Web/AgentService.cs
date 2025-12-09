using System.ClientModel;
using AutomaticInterface;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Data;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;

namespace MicrosoftAgentFramework.Web;

[GenerateAutomaticInterface]
public class AgentService : IAgentService
{
    public ChatClient GetChatClient(string deploymentName)
    {
        string endpoint = Environment.GetEnvironmentVariable("FOUNDRY_ENDPOINT") ?? throw new Exception("No ENDPOINT");
        string key = Environment.GetEnvironmentVariable("FOUNDRY_KEY") ?? throw new Exception("No API KEY");

        AzureOpenAIClient client = new(new Uri(endpoint), new ApiKeyCredential(key));
        return client.GetChatClient(deploymentName);
    }

    public AIAgent GetAgent(string instructions, string agentName, string deploymentName)
    {
        if (string.IsNullOrEmpty(deploymentName))
        {
            throw new Exception("No deployment name provided.");
        }
        ChatClient chatClient = GetChatClient(deploymentName);
        AIAgent agent = chatClient.CreateAIAgent(
             instructions: instructions,
             name: agentName             
         );
        return agent;
    }

    public AIAgent GetAgentWithRAG(string instructions, string agentName, string deploymentName)
    {                
        TextSearchProviderOptions textSearchOptions = new()
        {
            // Run the search prior to every model invocation and keep a short rolling window of conversation context.
            SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,
            RecentMessageMemoryLimit = 6,
        };

        ChatClient chatClient = GetChatClient(deploymentName);
        AIAgent agent = chatClient
            .CreateAIAgent(new ChatClientAgentOptions
            {
                Instructions = instructions,
                Name = agentName,
                AIContextProviderFactory = ctx => new TextSearchProvider(SearchAdapter, ctx.SerializedState, ctx.JsonSerializerOptions, textSearchOptions)
            });
        return agent;
    }

    static Task<IEnumerable<TextSearchProvider.TextSearchResult>> SearchAdapter(string query, CancellationToken cancellationToken)
    {
        // The mock search inspects the user's question and returns pre-defined snippets
        // that resemble documents stored in an external knowledge source.
        List<TextSearchProvider.TextSearchResult> results = [];

        if (query.Contains("return", StringComparison.OrdinalIgnoreCase) || query.Contains("refund", StringComparison.OrdinalIgnoreCase))
        {
            results.Add(new()
            {
                SourceName = "Contoso Outdoors Return Policy",
                SourceLink = "https://contoso.com/policies/returns",
                Text = "Customers may return any item within 30 days of delivery. Items should be unused and include original packaging. Refunds are issued to the original payment method within 5 business days of inspection."
            });
        }

        return Task.FromResult<IEnumerable<TextSearchProvider.TextSearchResult>>(results);
    }

}
