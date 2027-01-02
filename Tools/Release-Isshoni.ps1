# 2026-12-31: Package an already verified build. Publishing is explicit.
[CmdletBinding()]
param(
    [string]$BuildDirectory = 'Builds/Isshoni-0210',
    [switch]$Publish,
    [string]$NotesFile
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use PowerShell 7.' }
$repo = 'ayumocha/Moniqi.Practice'
$id = 'IsshoniBandHelper'
$root = (Resolve-Path -LiteralPath $BuildDirectory).Path
$manifest = Get-Content -Raw -LiteralPath "$root/plugin/$id.json" | ConvertFrom-Json
$version = [version]$manifest.AssemblyVersion
$tag = "isshoni-v$($version.ToString(3))"
if ($version.Revision -gt 0) { $tag += ".$($version.Revision)" }
$dist = (New-Item -ItemType Directory -Force -Path "$root/releases/$tag").FullName
$files = @("$id.dll","$id.deps.json","$id.json",'AnoMech.Relay.dll','NAudio.Core.dll',
    'NAudio.WinMM.dll','NVorbis.dll','LICENSE.AnoMech.md','LICENSE.XIVInTheShell.md','NOTICE.txt')
$act = 'Isshoni.ACT.dll'
if ($manifest.InternalName -cne $id -or $manifest.DalamudApiLevel -lt 1) { throw 'Unexpected manifest.' }
foreach ($path in "$root/plugin/$id.dll","$root/act/$act") {
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($path)
    if ($assembly.Version -ne $version -or "$($assembly.Name).dll" -cne (Split-Path $path -Leaf)) {
        throw "Manifest mismatch for $path"
    }
}
$zip = "$dist/$id.zip"
$buffer = [IO.MemoryStream]::new()
$archive = [IO.Compression.ZipArchive]::new($buffer,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,"$root/plugin/$file",$file)
    }
} finally { $archive.Dispose() }
[IO.File]::WriteAllBytes($zip,$buffer.ToArray())
Copy-Item -LiteralPath "$root/act/$act" -Destination "$dist/$act"
$url = "https://github.com/$repo"
$asset = "$url/releases/download/$tag/$id.zip"
foreach ($property in 'DownloadLinkInstall','DownloadLinkUpdate') {
    $manifest | Add-Member -Force -NotePropertyName $property -NotePropertyValue $asset
}
$manifest | Add-Member -Force -NotePropertyName RepoUrl -NotePropertyValue "$url/releases/tag/$tag"
$manifest | Add-Member -Force -NotePropertyName LastUpdate -NotePropertyValue ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString())
$index = "$dist/isshoni.json"
ConvertTo-Json -InputObject @($manifest) -Depth 10 | Set-Content -LiteralPath $index -Encoding utf8NoBOM
$assets = @($zip,"$dist/$act",$index)
$assets | ForEach-Object { "$((Get-FileHash $_).Hash.ToLowerInvariant())  $(Split-Path $_ -Leaf)" } |
    Set-Content -LiteralPath "$dist/SHA256SUMS.txt" -Encoding ascii
Write-Output "Prepared $dist"
if (!$Publish) { return }
if (!$NotesFile -or !(Test-Path -LiteralPath $NotesFile -PathType Leaf)) { throw 'Supply release notes.' }
$commit = git rev-parse --verify "refs/tags/$tag^{commit}"
if ($LASTEXITCODE -or !$commit -or $commit -ne (git rev-parse HEAD)) { throw "Tag the verified source as $tag first." }
$feed = "repos/$repo/contents/isshoni.json"
$tree = gh api "repos/$repo/git/trees/updates" | ConvertFrom-Json
if ($LASTEXITCODE -or !$tree.sha -or $tree.truncated) { throw 'Cannot inspect the existing feed.' }
$previous = $tree.tree | Where-Object path -eq 'isshoni.json'
$body = @{message="Update Isshoni to $version";branch='updates';content=[Convert]::ToBase64String([IO.File]::ReadAllBytes($index))}
if ($previous) {
    $blob = gh api "repos/$repo/git/blobs/$($previous.sha)" | ConvertFrom-Json
    if ($LASTEXITCODE -or !$blob.content) { throw 'Cannot read the previous feed.' }
    $old = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($blob.content)) | ConvertFrom-Json
    if ($old.InternalName -cne $id -or [version]$old.AssemblyVersion -ge $version) { throw 'Expected a newer Isshoni version.' }
    $body.sha = $previous.sha
}
gh release create $tag @assets "$dist/SHA256SUMS.txt" --repo $repo --verify-tag --title "一休尼乐队小帮手 $($tag.Substring(8))" --notes-file $NotesFile
if ($LASTEXITCODE) { throw 'Release creation failed. Feed unchanged.' }
foreach ($file in $assets) {
    $leaf = Split-Path $file -Leaf
    Invoke-WebRequest "$url/releases/download/$tag/$leaf" -OutFile "$dist/check-$leaf" -MaximumRetryCount 3 -RetryIntervalSec 3
    if ((Get-FileHash "$dist/check-$leaf").Hash -ne (Get-FileHash $file).Hash) { throw "Public download mismatch for $leaf" }
}
$body | ConvertTo-Json -Compress | gh api --method PUT $feed --input - --jq '.commit.sha'
if ($LASTEXITCODE) { throw 'Release is public but updating the feed failed.' }
Write-Output "https://raw.githubusercontent.com/$repo/updates/isshoni.json"
