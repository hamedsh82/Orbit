# Modified for Orbit, based on BrimDeck's packaging process.
# Run with PowerShell 7 from a clean checkout on Windows x64, with the .NET 10 SDK.
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
$ErrorActionPreference='Stop'
$root=(Resolve-Path .).Path
$out=Join-Path $root (".artifacts/Orbit-"+[Guid]::NewGuid().ToString('N'))
$stage=Join-Path $out 'app'
$ver=([xml](Get-Content 'src/BrimDeck/BrimDeck.csproj' -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
if($ver -notmatch '^\d+\.\d+\.\d+$'){throw 'Expected stable release version'}
. (Join-Path $PSScriptRoot 'ReleaseNotes.ps1')
function Publish-OrbitPart([string]$Part,[string]$Dest,[string]$Rid='win-x64',[string[]]$Props=@()){
    dotnet publish "src/$Part/$Part.csproj" -c Release -r $Rid --self-contained true "-p:Version=$ver" -p:SatelliteResourceLanguages=en -p:DebugType=None -p:DebugSymbols=false -o $Dest @Props
    if ($LASTEXITCODE) {throw "Failed to publish $Part for $Rid"}
}
foreach($part in 'Startup','Sensors'){
    Publish-OrbitPart "BrimDeck.$part" "$out/$part" 'win-x64' @('-p:PublishSingleFile=true','-p:PublishTrimmed=true','-p:EnableCompressionInSingleFile=true')
    New-Item -ItemType Directory -Force $stage | Out-Null
    Copy-Item -LiteralPath "$out/$part/Orbit.$part.exe" -Destination $stage
}
foreach($part in 'Notify','Cli'){Publish-OrbitPart "BrimDeck.$part" $stage}
foreach($rid in 'linux-x64','linux-arm64','linux-musl-x64','linux-musl-arm64'){
    Publish-OrbitPart 'BrimDeck.WslAgent' "$stage/wsl/$rid" $rid
}

Publish-OrbitPart 'BrimDeck' $stage
$dest=Join-Path $out 'dist'
New-Item $dest -ItemType Directory | Out-Null
dotnet restore installer/InnoSetup.csproj
if($LASTEXITCODE){throw 'Inno Setup restore failed'}
$packages=(Get-Content installer/obj/project.assets.json -Raw|ConvertFrom-Json).packageFolders.PSObject.Properties.Name | Select-Object -First 1
$compiler=Join-Path $packages 'tools.innosetup/7.1.0/tools/ISCC.exe'
if(!(Test-Path $compiler)){throw 'ISCC.exe unavailable'}
foreach($f in 'Orbit.exe','Orbit.Sensors.exe','Orbit.Startup.exe','Orbit.Notify.exe','orbit-cli.exe','NOTICE','LICENSE','Fonts/Estedad-OFL.txt','Licenses/Iconsax.txt','ThirdPartyNotices.txt','Licenses/TagLibSharp-LGPL-2.1.txt','Licenses/Microsoft.Data.Sqlite-MIT.txt','TagLibSharp.dll'){
 if(!(Test-Path (Join-Path $stage $f))){throw "Missing $f"}
}
if(Get-ChildItem $stage -Recurse -File | Where-Object Name -Match '\.(pdb|mp3|wav|lrc|db|log|bak)$|settings\.json|^BrimDeck'){throw 'Review unexpected staged files'}
& $compiler '/Qp' "/DAppVersion=$ver" "/DSourceDir=$stage" "/O$dest" '/DCompression=lzma2/fast' installer/BrimDeck.iss
if($LASTEXITCODE){throw 'Inno Setup failed'}
. (Join-Path $PSScriptRoot 'PortablePackage.ps1')
$portable=New-PortablePackage -SourceDir $stage -Destination (Join-Path $dest "Orbit-$ver-Portable-x64.zip")
$source=Join-Path $dest 'TagLibSharp-2.3.0-source.zip'
Invoke-WebRequest -Uri 'https://codeload.github.com/mono/taglib-sharp/zip/refs/tags/TaglibSharp-2.3.0.0' -OutFile $source
if((Get-FileHash $source).Hash -ne 'D154D28547EEC98D52EF38838055E0DD716571AAF0E7C18E0DF08A99C6A3DF33'){throw 'Review source archive against commit b5ae84f2e84087bf160bb0471420200dd2b5d809 before redistribution'}
$setup=Get-Item (Join-Path $dest "Orbit-$ver-Setup.exe")
$manifest=[ordered]@{
    version=$ver
    notes=Read-ReleaseNotes (Join-Path $root "orbit-releases/$ver.md")
    portable=[ordered]@{
        file=$portable.Name
        size=$portable.Length
        sha256=(Get-FileHash $portable.FullName).Hash.ToLowerInvariant()
    }
    file=$setup.Name
    size=$setup.Length
    sha256=(Get-FileHash $setup.FullName).Hash.ToLowerInvariant()
}
[IO.File]::WriteAllText((Join-Path $dest 'update.json'), ($manifest | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
Get-ChildItem $dest -File | Sort-Object Name | ForEach-Object { (Get-FileHash $_.FullName).Hash.ToLowerInvariant()+'  '+$_.Name } | Set-Content "$dest/SHA256SUMS.txt" -Encoding ascii
Write-Host "Orbit files are in $dest"
} finally {Pop-Location}
