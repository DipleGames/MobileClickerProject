# Test environment only. Without -Apply all steps are local previews.
[CmdletBinding()]
param(
    [Alias('Pack100')] [string] $Pack1,
    [Alias('Pack550')] [string] $Pack2,
    [Alias('Pack1200')] [string] $Pack3,
    [ValidateRange(0, 2147483647)] [int] $SecretVersion = 0,
    [switch] $WithRefundSchedule,
    [switch] $Apply,
    [switch] $Editor,
    [ValidatePattern('^[A-F0-9]{64}$')] [string] $CheckedPlan
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$project = 'slash-monster'
$region = 'asia-northeast3'
$service = 'slash-monster-shop-test'
$job = 'slash-monster-voids-test'
$schedule = 'slash-monster-voids-hourly-test'
$secret = 'slash-monster-play-client-secret-test'
$runtime = "slash-monster-server@$project.iam.gserviceaccount.com"
$publisher = "slash-monster-publisher@$project.iam.gserviceaccount.com"
$schedulerId = 'slash-monster-scheduler'
$scheduler = "$schedulerId@$project.iam.gserviceaccount.com"
$source = (Resolve-Path (Join-Path $PSScriptRoot '../SlashMonster.Api')).Path
$settings = Join-Path $PSScriptRoot '../../Assets/GooglePlayGames/Resources/PlayGamesSettings.asset'

# /// <summary>Only send known status markers to the editor.</summary>
function Write-ShopStage
{
    param([string] $Name)
    if ($Editor)
    {
        Write-Host "SHOP_STAGE $Name"
    }
}

# /// <summary>Bind editor confirmation to the checked source files, catalog, and options.</summary>
function Get-ShopPlanId
{
    $paths = @($PSCommandPath, $settings)
    foreach ($name in 'appsettings.Development.json', 'Dockerfile', '.dockerignore', '.gcloudignore', 'Program.cs', 'SlashMonster.Api.csproj')
    {
        $paths += Join-Path $source $name
    }
    foreach ($folder in 'Shop', 'Storage', 'Google')
    {
        $paths += Get-ChildItem -LiteralPath (Join-Path $source $folder) -Filter '*.cs' -File -Recurse |
            Sort-Object FullName | Select-Object -ExpandProperty FullName
    }
    $lines = @("$project|$service|$region|$SecretVersion|$WithRefundSchedule|$Pack1|$Pack2|$Pack3")
    foreach ($path in $paths)
    {
        $lines += "$path|$((Get-FileHash -LiteralPath $path -Algorithm SHA256 -ErrorAction Stop).Hash)"
    }
    $sha = [Security.Cryptography.SHA256]::Create()
    try
    {
        $bytes = [Text.Encoding]::UTF8.GetBytes(($lines -join '|'))
        return [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '')
    }
    finally
    {
        $sha.Dispose()
    }
}

# /// <summary>Reject changed inputs before applying cloud settings or uploading a revision.</summary>
function Assert-ShopPlan
{
    if ($Editor -and (Get-ShopPlanId) -cne $CheckedPlan)
    {
        Write-ShopStage 'changed'
        throw 'Run the editor check again before deploying.'
    }
}

if ($Editor)
{
    Write-ShopStage 'files'
    if ($project -cne 'slash-monster' -or $service -cne 'slash-monster-shop-test' -or $region -cne 'asia-northeast3')
    {
        throw 'Unexpected editor deployment target.'
    }
    if (!$Apply)
    {
        $CheckedPlan = Get-ShopPlanId
    }
    Assert-ShopPlan
}
Write-ShopStage 'client'
$web = Select-String -LiteralPath $settings -Pattern '^\s*mWebClientId:\s*(\d+-[a-z0-9]+\.apps\.googleusercontent\.com)\s*$'
if (!$web -or @($web).Count -ne 1)
{
    throw 'Set the Play Games web client ID in Unity first.'
}
$clientId = $web.Matches[0].Groups[1].Value
Write-ShopStage 'catalog'
$catalog = (Get-Content -LiteralPath (Join-Path $source 'appsettings.Development.json') -Raw -Encoding UTF8 | ConvertFrom-Json).Shop
$packIds = @($Pack1, $Pack2, $Pack3)
if ($catalog.Products.Count -ne 3 -or $catalog.Offers.Count -ne 3)
{
    throw 'Expected three packs and three offers in the shop catalog.'
}
# /// <summary>Check values before including them in the comma-separated Cloud Run environment.</summary>
function Assert-ShopCatalogNumber
{
    param($Value, [int] $Minimum = 1)
    if (($Value -isnot [int] -and $Value -isnot [long]) -or $Value -lt $Minimum -or $Value -gt [int]::MaxValue)
    {
        throw 'Invalid integer in shop catalog.'
    }
}
$usedIds = @()
foreach ($row in ($catalog.Products + $catalog.Offers))
{
    if ($row.PlayId -isnot [string] -or $row.PlayId -cnotmatch '^[a-z0-9][a-z0-9_.]{0,119}\z' -or
        $row.PlayId -match '^(demo_|preview_|android\.test\.)' -or $row.PlayId -in $usedIds)
    {
        throw 'Invalid or duplicate shop ID.'
    }
    $usedIds += $row.PlayId
}
$common = @("FirestoreProject=$project", "Play__PublisherServiceAccount=$publisher", 'Play__TestPurchasesOnly=true')
$variables = $common + "Play__ClientId=$clientId"
for ($i = 0; $i -lt $packIds.Count; $i++)
{
    $pack = $catalog.Products[$i]
    $offer = $catalog.Offers[$i]
    Assert-ShopCatalogNumber $pack.Amount
    Assert-ShopCatalogNumber $pack.Bonus 0
    Assert-ShopCatalogNumber $offer.ItemId
    Assert-ShopCatalogNumber $offer.Count
    Assert-ShopCatalogNumber $offer.Cost
    if ($pack.Bonus -ge $pack.Amount -or $offer.ItemId -gt 3)
    {
        throw 'Check the pack bonus and the offer item ID.'
    }
    $expected = $pack.PlayId
    $id = $packIds[$i]
    if (!$id -and !$Apply)
    {
        $id = $expected
    }
    if ($id -cne $expected)
    {
        throw "Confirm Play ID '$expected' for pack $($i + 1)."
    }
    $variables += "Shop__Products__${i}__Id=$id", "Shop__Products__${i}__Amount=$($pack.Amount)"
    $variables += "Shop__Offers__${i}__Id=$($offer.PlayId)"
    foreach ($field in 'ItemId', 'Count', 'Cost')
    {
        $variables += "Shop__Offers__${i}__$field=$($offer.$field)"
    }
}
if (($Apply -or $Editor) -and $SecretVersion -lt 1)
{
    throw 'Pass a numeric Secret Manager version. Never pass the secret value.'
}
$version = if ($SecretVersion) { $SecretVersion } else { 'PREVIEW' }

# /// <summary>Run a scoped CLI command only after explicit opt-in and stop at the first error.</summary>
function Invoke-ShopCloud
{
    param([string[]] $Arguments)
    if (!$Apply)
    {
        Write-Host ('[preview] gcloud ' + ($Arguments -join ' ') + " --project=$project")
        return
    }
    $output = & $cli @Arguments "--project=$project" --quiet --format=json
    if ($LASTEXITCODE -ne 0)
    {
        throw "gcloud $($Arguments[0]) $($Arguments[1]) failed. Check the preceding CLI error."
    }
    if ($output)
    {
        return ($output -join [Environment]::NewLine | ConvertFrom-Json)
    }
}

if ($Apply -or $Editor)
{
    Write-ShopStage 'cli'
    $cli = Join-Path $env:LOCALAPPDATA 'Google\Cloud SDK\google-cloud-sdk\bin\gcloud.cmd'
    if (!(Test-Path -LiteralPath $cli))
    {
        $cli = (Get-Command gcloud.cmd -CommandType Application).Source
    }
    if (!$Apply)
    {
        Assert-ShopPlan
        Write-Host "SHOP_CHECKED $CheckedPlan"
        return
    }
    Write-ShopStage 'account'
    $billing = Invoke-ShopCloud @('billing', 'projects', 'describe', $project)
    if (!$billing.billingEnabled)
    {
        throw 'Cloud Billing is not linked to the test project.'
    }
    $info = Invoke-ShopCloud @('projects', 'describe', $project)
    if (!$clientId.StartsWith("$($info.projectNumber)-"))
    {
        throw 'Play Games and Cloud Run must use the configured project.'
    }
    foreach ($account in $runtime, $publisher)
    {
        $null = Invoke-ShopCloud @('iam', 'service-accounts', 'describe', $account)
    }
    Write-ShopStage 'upload'
    $files = & $cli meta list-files-for-upload $source
    if ($LASTEXITCODE -ne 0 -or !$files -or $files -notcontains 'Dockerfile' -or $files -notcontains 'Program.cs')
    {
        throw 'Cannot verify the upload list.'
    }
    foreach ($file in $files)
    {
        if ($file -cnotmatch '^(Dockerfile|\.dockerignore|Program\.cs|SlashMonster\.Api\.csproj|(Shop|Storage|Google)[\\/][A-Za-z0-9]+\.cs)$')
        {
            throw "Unexpected upload file: $file"
        }
    }
}

Assert-ShopPlan
Write-ShopStage 'apis'
$apis = @('run.googleapis.com', 'cloudbuild.googleapis.com', 'artifactregistry.googleapis.com', 'secretmanager.googleapis.com')
if ($WithRefundSchedule)
{
    $apis += 'cloudscheduler.googleapis.com'
}
$null = Invoke-ShopCloud (@('services', 'enable') + $apis)
Write-ShopStage 'secret'
$secretInfo = Invoke-ShopCloud @('secrets', 'versions', 'describe', "$version", "--secret=$secret")
if ($Apply -and $secretInfo.state -ne 'ENABLED')
{
    throw 'Enable the selected secret version first.'
}
$null = Invoke-ShopCloud @('secrets', 'add-iam-policy-binding', $secret, "--member=serviceAccount:$runtime", '--role=roles/secretmanager.secretAccessor')
$deploy = @('run', 'deploy', $service, "--source=$source", "--region=$region", "--service-account=$runtime",
    '--allow-unauthenticated', '--min=0', '--max=2', '--concurrency=20', '--cpu=1', '--memory=512Mi', '--timeout=30s',
    "--set-secrets=Play__ClientSecret=$($secret):$version", "--set-env-vars=$($variables -join ',')")
Assert-ShopPlan
Write-ShopStage 'deploy'
$null = Invoke-ShopCloud $deploy
$revision = 'PREVIEW'
if ($Apply)
{
    Write-ShopStage 'revision'
    $status = (Invoke-ShopCloud @('run', 'services', 'describe', $service, "--region=$region")).status
    $revision = $status.latestReadyRevisionName
    if (!$revision -or $revision -ne $status.latestCreatedRevisionName)
    {
        throw 'The latest revision is not ready.'
    }
    if ($Editor)
    {
        if ($status.url -cnotmatch '^https://[a-z0-9.-]+\.run\.app/?\z')
        {
            throw 'Cannot confirm the Cloud Run service URL.'
        }
        Write-Host "SHOP_URL $($status.url)"
    }
    else
    {
        Write-Host "Test server URL for Unity: $($status.url)"
    }
}
if (!$WithRefundSchedule)
{
    return
}

# Pin the job to the service image. The job needs no OAuth client secret.
Write-ShopStage 'job'
$details = Invoke-ShopCloud @('run', 'revisions', 'describe', $revision, "--region=$region")
$image = 'PREVIEW_DIGEST'
if ($Apply)
{
    $image = $details.status.imageDigest
    if ($image -cnotmatch '^asia-northeast3-docker\.pkg\.dev/slash-monster/[\w./-]+@sha256:[0-9a-f]{64}$')
    {
        throw 'Cannot confirm the image digest for the test revision.'
    }
}
$null = Invoke-ShopCloud @('run', 'jobs', 'deploy', $job, "--image=$image", "--region=$region",
    "--service-account=$runtime", '--tasks=1', '--max-retries=1', '--task-timeout=600s',
    '--args=--sync-voids', "--set-env-vars=$($common -join ',')")
$accounts = @(Invoke-ShopCloud @('iam', 'service-accounts', 'list', "--filter=email=$scheduler"))
if ($accounts.Count -eq 0)
{
    $null = Invoke-ShopCloud @('iam', 'service-accounts', 'create', $schedulerId)
}
$null = Invoke-ShopCloud @('run', 'jobs', 'add-iam-policy-binding', $job, "--region=$region",
    "--member=serviceAccount:$scheduler", '--role=roles/run.invoker')
Write-ShopStage 'schedule'
$jobs = @(Invoke-ShopCloud @('scheduler', 'jobs', 'list', "--location=$region"))
$name = "projects/$project/locations/$region/jobs/$schedule"
$operation = 'create'
if ($Apply -and ($jobs | Where-Object { $_.name -eq $name }))
{
    $operation = 'update'
}
$uri = "https://run.googleapis.com/v2/projects/$project/locations/$region/jobs/$($job):run"
$null = Invoke-ShopCloud @('scheduler', 'jobs', $operation, 'http', $schedule, "--location=$region",
    '--schedule=17 * * * *', '--time-zone=Asia/Seoul', '--http-method=POST', "--uri=$uri",
    "--oauth-service-account-email=$scheduler")
Write-ShopStage 'scheduled'
