FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble@sha256:e4f02c02f087efd118ac2d279306df7ef2c686945dd9e42e53a5666564830cd7 AS runtime
USER root
RUN apt-get update && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
ENV HOME=/tmp DOTNET_EnableDiagnostics=0
USER 1000:1000

FROM runtime AS api
COPY --chown=1000:1000 api/ ./
ENTRYPOINT ["dotnet", "Carnicerias.Api.dll"]

FROM runtime AS bootstrap
COPY --chown=1000:1000 bootstrap/ ./
ENTRYPOINT ["dotnet", "Carnicerias.Bootstrap.dll"]
