param(
    [Parameter(Mandatory = $true)][string]$migrationName
)

dotnet ef migrations add $migrationName -s ..\EveOnline.Industry.Infrastructure.DummyExecutable\