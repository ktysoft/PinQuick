# Publish klasöründeki dosyalar için NSIS kaldırma komutları üretir. Kaldırıcı böylece
# yalnız kurulan dosyaları siler; kullanıcının aynı klasördeki dosyalarına dokunmaz.
param(
    [Parameter(Mandatory)] [string] $PublishDir,
    [Parameter(Mandatory)] [string] $OutputFile
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $PublishDir).Path.TrimEnd('\')
$items = Get-ChildItem -LiteralPath $root -Recurse -Force

$lines = @($items | Where-Object { -not $_.PSIsContainer } | ForEach-Object {
    'Delete "$INSTDIR' + $_.FullName.Substring($root.Length).Replace('$', '$$') + '"'
})
$lines += @($items | Where-Object { $_.PSIsContainer } |
    Sort-Object { $_.FullName.Length } -Descending |
    ForEach-Object { 'RMDir "$INSTDIR' + $_.FullName.Substring($root.Length).Replace('$', '$$') + '"' })

[IO.File]::WriteAllLines($OutputFile, $lines, (New-Object Text.UTF8Encoding $true))
