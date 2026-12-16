using System.Reflection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

internal static class OpenApiGeneration
{
    internal static void Configure(OpenApiOptions options)
    {
        // Untagged polymorphism is represented by anyOf alone on the wire.
        options.AddSchemaTransformer(
            (schema, context, _) =>
            {
                if (
                    context.JsonTypeInfo.PolymorphismOptions is { } polymorphism
                    && polymorphism.DerivedTypes.All(type =>
                        type.TypeDiscriminator is null
                    )
                )
                    schema.Discriminator = null;
                return Task.CompletedTask;
            }
        );
        options.AddOperationTransformer(
            (operation, context, cancellationToken) =>
            {
                var nullable = context
                    .Description.ActionDescriptor.EndpointMetadata.OfType<NullableJsonResponseMetadata>()
                    .SingleOrDefault();
                if (
                    nullable is not null
                    && operation.Responses?.TryGetValue(
                        nullable.StatusCode.ToString(),
                        out var response
                    ) == true
                    && response.Content is not null
                )
                {
                    foreach (var content in response.Content.Values)
                    {
                        if (content.Schema is not null)
                            content.Schema = new OpenApiSchema
                            {
                                AnyOf =
                                [
                                    content.Schema,
                                    new OpenApiSchema
                                    {
                                        Type = JsonSchemaType.Null,
                                    },
                                ],
                            };
                    }
                }
                return Task.CompletedTask;
            }
        );
    }

    // The SDK's document generator invokes the real route composition with a
    // mock server. It must not seed a database or open the normal server host.
    internal static bool IsActive =>
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    internal static WebApplicationBuilder CreateBuilder(string[] args)
    {
        if (!IsActive)
            return WebApplication.CreateBuilder(args);

        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                Args = args,
                EnvironmentName = Environments.Development,
            }
        );
        // Registration needs a valid connection string, but document generation
        // never resolves a query or opens this connection.
        builder.Configuration["ConnectionStrings:StudyDb"] =
            "Server=127.0.0.1;Database=EStudyContractGeneration;Integrated Security=True;Encrypt=True";
        builder.Configuration["LocalDemo:SeedOnStartup"] = "false";
        builder.Configuration["Application:Mode"] = "LocalDemo";
        builder.Configuration["LocalDemo:SqlPassword"] = null;
        builder.Configuration["DataProtection:KeysPath"] = Path.Combine(
            Path.GetTempPath(),
            "EStudy",
            "ContractGeneration",
            "DataProtectionKeys"
        );
        return builder;
    }
}
