[CmdletBinding()]
param(
    # The published showcase (dotnet publish site/OmniEurope.Blazor.Showcase --output <here>): wwwroot and the
    # static assets endpoints manifest, as deploy/docker/Dockerfile.front copies them beside the host.
    [string]$PublishDirectory = (Join-Path $PSScriptRoot '..\artifacts\showcase-front')
)

# The static host of the deployed showcase (deploy/docker/StaticServer.Program.cs), built and run the way
# Dockerfile.front does it (a throw-away `dotnet new web` project, the published wwwroot and the endpoints manifest
# named after the host's assembly), then asked for what a browser and a plain client ask:
# - a deep Blazor route (/components/button) without Accept-Encoding, with identity, gzip and br: 200, the HTML
#   shell, never encoded unless asked (a route answered 500 without compression before, the fallback matching the
#   shell and each of its pre-compressed variants at once);
# - the root, a fingerprinted framework file (in clear when not asked compressed) and the never-served _headers file.
$ErrorActionPreference = 'Stop'
$PublishDirectory = (Resolve-Path -LiteralPath $PublishDirectory).Path
$manifest = Get-ChildItem -LiteralPath $PublishDirectory -Filter '*.staticwebassets.endpoints.json' | Select-Object -First 1
if (-not (Test-Path -LiteralPath (Join-Path $PublishDirectory 'wwwroot\index.html')) -or -not $manifest) {
    throw "No published showcase under $PublishDirectory (wwwroot\index.html and *.staticwebassets.endpoints.json are required)."
}

$port = 8080
$origin = "http://localhost:$port"
& (Join-Path $PSScriptRoot 'Assert-ProbePortFree.ps1') -Uri "$origin/" -Port $port

$work = Join-Path ([System.IO.Path]::GetTempPath()) ("oe-static-server-" + [guid]::NewGuid().ToString('N'))
$project = Join-Path $work 'StaticServer'
$run = Join-Path $work 'run'
$server = $null
$client = $null
try {
    & dotnet new web --no-https --name StaticServer --output $project | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'dotnet new web failed.' }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot '..\deploy\docker\StaticServer.Program.cs') -Destination (Join-Path $project 'Program.cs') -Force
    & dotnet publish (Join-Path $project 'StaticServer.csproj') --configuration Release --output $run --nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The static host does not build.' }
    Copy-Item -LiteralPath (Join-Path $PublishDirectory 'wwwroot') -Destination $run -Recurse
    Copy-Item -LiteralPath $manifest.FullName -Destination (Join-Path $run 'StaticServer.staticwebassets.endpoints.json')

    $log = Join-Path $work 'server.log'
    $server = Start-Process -FilePath 'dotnet' -ArgumentList @((Join-Path $run 'StaticServer.dll'), '--contentRoot', $run) `
        -WorkingDirectory $run -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -NoNewWindow
    & (Join-Path $PSScriptRoot 'Wait-ProbeHost.ps1') -Uri "$origin/" -Process $server -HostName 'showcase static host' | Out-Null

    # No automatic decompression: the client sends exactly the Accept-Encoding of each case, or none.
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.AutomaticDecompression = [System.Net.DecompressionMethods]::None
    $client = [System.Net.Http.HttpClient]::new($handler)
    $failures = [System.Collections.Generic.List[string]]::new()
    function Get-Answer([string]$path, [string]$encoding) {
        $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Get, "$origin$path")
        if ($encoding) { [void]$request.Headers.TryAddWithoutValidation('Accept-Encoding', $encoding) }
        $response = $client.SendAsync($request).GetAwaiter().GetResult()
        [pscustomobject]@{
            Status   = [int]$response.StatusCode
            Type     = "$($response.Content.Headers.ContentType)"
            Encoding = ($response.Content.Headers.ContentEncoding -join ',')
            Body     = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
        }
    }

    foreach ($encoding in @($null, 'identity', 'gzip', 'br')) {
        $label = if ($encoding) { $encoding } else { 'no Accept-Encoding' }
        foreach ($path in @('/components/button', '/')) {
            $answer = Get-Answer $path $encoding
            $expected = if ($encoding -in @('gzip', 'br')) { $encoding } else { '' }
            # A compressed answer only when it was asked for; the shell may come in clear either way.
            if ($answer.Status -ne 200 -or -not $answer.Type.StartsWith('text/html', [StringComparison]::OrdinalIgnoreCase) -or $answer.Encoding -notin @('', $expected)) {
                $failures.Add("$path ($label): $($answer.Status) '$($answer.Type)' encoded '$($answer.Encoding)', expected 200 text/html in clear or encoded '$expected'")
                continue
            }
            if (-not $answer.Encoding -and -not [System.Text.Encoding]::UTF8.GetString($answer.Body).Contains('blazor.webassembly', [StringComparison]::Ordinal)) {
                $failures.Add("$path ($label): the body is not the Blazor shell")
            }
        }
    }

    $headersFile = Get-Answer '/_headers' $null
    if ($headersFile.Status -ne 404) { $failures.Add("/_headers: $($headersFile.Status), expected 404") }
    $script = Get-ChildItem -LiteralPath (Join-Path $run 'wwwroot\_framework') -File |
        Where-Object { $_.Name -match '\.[a-z0-9]{10}\.(?:js|wasm)$' } | Select-Object -First 1
    if ($script) {
        $asset = Get-Answer "/_framework/$($script.Name)" $null
        if ($asset.Status -ne 200 -or $asset.Encoding) { $failures.Add("/_framework/$($script.Name): $($asset.Status) encoded '$($asset.Encoding)', expected 200 in clear") }
    }
    else {
        $failures.Add('No fingerprinted framework file in the published wwwroot.')
    }

    if ($failures.Count -gt 0) {
        Write-Host ($failures -join [Environment]::NewLine)
        if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 40 | Write-Host }
        throw "The showcase static host failed $($failures.Count) check(s)."
    }

    Write-Host 'Showcase static host passed: deep routes and the root answer the shell with and without compression.'
}
finally {
    if ($client) { $client.Dispose() }
    if ($server -and -not $server.HasExited) {
        Stop-Process -Id $server.Id -Force
        $server.WaitForExit()
    }
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
}
