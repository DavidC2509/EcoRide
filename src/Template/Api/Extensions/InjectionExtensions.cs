using Microsoft.OpenApi.Models;

namespace Template.Api.Extensions;

public static class InjectionExtensions
{
    public static IServiceCollection ConfigureResponseCaching(this IServiceCollection services)
        => services.AddResponseCaching();

    public static void ConfigureSwagger(this WebApplicationBuilder builder)
    {
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "David Template",
                Version = "v1",
                Description = "Backend Template",
                Contact = new OpenApiContact { Name = "davidfernando.chavez777@gmail.com" },
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "JWT Authorization header using the Bearer scheme."
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });
    }
}
