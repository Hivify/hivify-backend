# Multi-stage build for Hivify API
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy solution file and project files
COPY ["Hivify.slnx", "."]
COPY ["Api/Hivify.Api/Hivify.Api.csproj", "Api/Hivify.Api/"]
COPY ["Api/Hivify.Api.Tests/Hivify.Api.Tests.csproj", "Api/Hivify.Api.Tests/"]
COPY ["BuildingBlocks/BuildingBlocks.csproj", "BuildingBlocks/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
COPY ["Hivify.AI/Hivify.AI.csproj", "Hivify.AI/"]
COPY ["src/AppPlane/Complaints/Application/Complaints.Application.csproj", "src/AppPlane/Complaints/Application/"]
COPY ["src/AppPlane/Complaints/Domain/Complaints.Domain.csproj", "src/AppPlane/Complaints/Domain/"]
COPY ["src/AppPlane/Complaints/Infrastructure/Complaints.Infrastructure.csproj", "src/AppPlane/Complaints/Infrastructure/"]
COPY ["src/AppPlane/Departments/Application/Department.Application.csproj", "src/AppPlane/Departments/Application/"]
COPY ["src/AppPlane/Departments/Domain/Department.Domain.csproj", "src/AppPlane/Departments/Domain/"]
COPY ["src/AppPlane/Departments/Infrastructure/Department.Infrastructure.csproj", "src/AppPlane/Departments/Infrastructure/"]
COPY ["src/AppPlane/DocumentsMgmt/DocumentsMgmt.Application/DocumentsMgmt.Application.csproj", "src/AppPlane/DocumentsMgmt/DocumentsMgmt.Application/"]
COPY ["src/AppPlane/Feeds/Application/Feeds.Application.csproj", "src/AppPlane/Feeds/Application/"]
COPY ["src/AppPlane/Feeds/Domain/Feeds.Domain.csproj", "src/AppPlane/Feeds/Domain/"]
COPY ["src/AppPlane/Feeds/Infrastructure/Feeds.Infrastructure.csproj", "src/AppPlane/Feeds/Infrastructure/"]
COPY ["src/AppPlane/Houses/Application/Houses.Application.csproj", "src/AppPlane/Houses/Application/"]
COPY ["src/AppPlane/Houses/Domain/Houses.Domain.csproj", "src/AppPlane/Houses/Domain/"]
COPY ["src/AppPlane/Houses/Infrastructure/Houses.Infrastructure.csproj", "src/AppPlane/Houses/Infrastructure/"]
COPY ["src/ControlPlane/AssociationsMgmt/Association.Application/Association.Application.csproj", "src/ControlPlane/AssociationsMgmt/Association.Application/"]
COPY ["src/ControlPlane/AssociationsMgmt/Association.Domain/Association.Domain.csproj", "src/ControlPlane/AssociationsMgmt/Association.Domain/"]
COPY ["src/ControlPlane/AssociationsMgmt/Association.Infrastructure/Association.Infrastructure.csproj", "src/ControlPlane/AssociationsMgmt/Association.Infrastructure/"]
COPY ["src/ControlPlane/Identity/Identity.Application/Identity.Application.csproj", "src/ControlPlane/Identity/Identity.Application/"]
COPY ["src/ControlPlane/Identity/Identity.Domain/Identity.Domain.csproj", "src/ControlPlane/Identity/Identity.Domain/"]
COPY ["src/ControlPlane/Identity/Identity.Infrastructure/Identity.Infrastructure.csproj", "src/ControlPlane/Identity/Identity.Infrastructure/"]
COPY ["src/ControlPlane/OnBoarding/OnBoarding.Application/OnBoarding.Application.csproj", "src/ControlPlane/OnBoarding/OnBoarding.Application/"]
COPY ["src/ControlPlane/OnBoarding/OnBoarding.Domain/OnBoarding.Domain.csproj", "src/ControlPlane/OnBoarding/OnBoarding.Domain/"]
COPY ["src/ControlPlane/OnBoarding/OnBoarding.Infrastructure/OnBoarding.Infrastructure.csproj", "src/ControlPlane/OnBoarding/OnBoarding.Infrastructure/"]
COPY ["src/ControlPlane/Tiering/Tiering.Application/Tiering.Application.csproj", "src/ControlPlane/Tiering/Tiering.Application/"]
COPY ["src/ControlPlane/Tiering/Tiering.Domain/Tiering.Domain.csproj", "src/ControlPlane/Tiering/Tiering.Domain/"]
COPY ["src/ControlPlane/Tiering/Tiering.Infrastructure/Tiering.Infrastructure.csproj", "src/ControlPlane/Tiering/Tiering.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Api/Hivify.Api/Hivify.Api.csproj"

# Copy all source files
COPY . .

# Build the project (Release configuration for production)
RUN dotnet build "Api/Hivify.Api/Hivify.Api.csproj" -c Release -o /app/build

# Publish the application
RUN dotnet publish "Api/Hivify.Api/Hivify.Api.csproj" -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

# Create non-root user
RUN useradd -m -u 1000 appuser

# Copy published application from build stage
COPY --from=build --chown=appuser:appuser /app/publish .

# Expose HTTP port (ASP.NET Core default is 8080 in containers)
EXPOSE 8080

# Set environment to Production by default
# Docker Compose can override this or pass it via environment variables
ENV ASPNETCORE_ENVIRONMENT=Production

# Switch to non-root user
USER appuser

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
	CMD dotnet --version || exit 1

# Run the application
ENTRYPOINT ["dotnet", "Hivify.Api.dll"]
