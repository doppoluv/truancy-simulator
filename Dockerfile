FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/ ./src/
RUN dotnet publish src/TruancySimulator.History/TruancySimulator.History.csproj -c Release -o /publish/history
RUN dotnet publish src/TruancySimulator.Teacher/TruancySimulator.Teacher.csproj -c Release -o /publish/teacher
RUN dotnet publish src/TruancySimulator.Student/TruancySimulator.Student.csproj -c Release -o /publish/student

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS history
WORKDIR /app
COPY --from=build /publish/history/ ./
ENTRYPOINT ["dotnet", "TruancySimulator.History.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS teacher
WORKDIR /app
COPY --from=build /publish/teacher/ ./
ENTRYPOINT ["dotnet", "TruancySimulator.Teacher.dll"]

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS student
WORKDIR /app
COPY --from=build /publish/student/ ./
ENTRYPOINT ["dotnet", "TruancySimulator.Student.dll"]
