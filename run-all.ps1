docker compose up -d

$root = $PSScriptRoot

$services = @(
    @{ Name = 'CatalogService :5001'; Path = "$root\CatalogService"; Port = 5001 },
    @{ Name = 'OrderService :5002';   Path = "$root\OrderService";   Port = 5002 },
    @{ Name = 'ReviewService :5003';  Path = "$root\ReviewService";  Port = 5003 },
    @{ Name = 'ApiGateway :5000';     Path = "$root\ApiGateway";     Port = 5000 }
)

foreach ($s in $services) {
    Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$Host.UI.RawUI.WindowTitle='$($s.Name)'; cd '$($s.Path)'; dotnet run --urls http://localhost:$($s.Port)"

    Start-Sleep -Seconds 3
}

Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$Host.UI.RawUI.WindowTitle='Frontend :5173'; cd '$root\frontend'; if (!(Test-Path node_modules)) { npm install }; npm run dev"