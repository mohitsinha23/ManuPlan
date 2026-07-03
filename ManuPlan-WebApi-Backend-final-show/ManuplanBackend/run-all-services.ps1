# Start ManuPlan API Gateway first
Write-Host "Starting API Gateway on port 5000..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\ManuPlan.Gateway\ManuPlan.Gateway.csproj'

# Wait for gateway to start
Start-Sleep -Seconds 2

# Start all 6 microservices
Write-Host "Starting IAMM on port 5001..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\ManuPlan.IAMM\ManuPlan.IAMM.csproj'

Write-Host "Starting Inventory on port 5002..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\Manuplan.Inventory\Manuplan.Inventory.csproj'

Write-Host "Starting MPSAndMRP on port 5003..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\ManuPlan.MPSAndMRP\ManuPlan.MPSAndMRP.csproj'

Write-Host "Starting ProductBOM on port 5004..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\ManuPlan.ProductBOM\ManuPlan.ProductBOM.csproj'

Write-Host "Starting Maintenance on port 5005..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\Manuplan.Maintenance\Manuplan.Maintenance.csproj'

Write-Host "Starting WorkExecution on port 5006..." -ForegroundColor Green
Start-Process powershell -ArgumentList 'dotnet run --project .\ManuPlan.WorkExecution\ManuPlan.WorkExecution.csproj'

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "All services are starting..." -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Gateway:      http://localhost:5000" -ForegroundColor Yellow
Write-Host "IAMM:         http://localhost:5001/swagger" -ForegroundColor Yellow
Write-Host "Inventory:    http://localhost:5002/swagger" -ForegroundColor Yellow
Write-Host "MPSAndMRP:    http://localhost:5003/swagger" -ForegroundColor Yellow
Write-Host "ProductBOM:   http://localhost:5004/swagger" -ForegroundColor Yellow
Write-Host "Maintenance:  http://localhost:5005/swagger" -ForegroundColor Yellow
Write-Host "WorkExecution:http://localhost:5006/swagger" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
