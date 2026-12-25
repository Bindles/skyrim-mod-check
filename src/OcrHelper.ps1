param([Parameter(Mandatory=$true)][string]$Path)
$ErrorActionPreference = 'Stop'
try {
  [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
  Add-Type -AssemblyName System.Runtime.WindowsRuntime
  $null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType=WindowsRuntime]
  $null = [Windows.Globalization.Language, Windows.Foundation, ContentType=WindowsRuntime]
  $null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Foundation, ContentType=WindowsRuntime]
  $null = [Windows.Storage.StorageFile, Windows.Foundation, ContentType=WindowsRuntime]
  $asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
  function Await($op, $type) {
    $task = $asTask.MakeGenericMethod($type).Invoke($null, @($op))
    $task.Wait()
    return $task.Result
  }
  $file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Path)) ([Windows.Storage.StorageFile])
  $stream = Await ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
  $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
  $bmp = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
  $lang = New-Object Windows.Globalization.Language "en-US"
  $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($lang)
  if ($null -eq $engine) { throw "Windows OCR engine is not available for en-US." }
  $res = Await ($engine.RecognizeAsync($bmp)) ([Windows.Media.Ocr.OcrResult])
  $lines = New-Object System.Collections.ArrayList
  foreach ($l in $res.Lines) {
    $words = New-Object System.Collections.ArrayList
    $minX = 999999; $minY = 999999; $maxX = 0; $maxY = 0
    foreach ($w in $l.Words) {
      $r = $w.BoundingRect
      $x = [int][math]::Round($r.X); $y = [int][math]::Round($r.Y); $ww = [int][math]::Round($r.Width); $hh = [int][math]::Round($r.Height)
      [void]$words.Add([pscustomobject]@{ text = $w.Text; x = $x; y = $y; w = $ww; h = $hh })
      if ($x -lt $minX) { $minX = $x }
      if ($y -lt $minY) { $minY = $y }
      if (($x + $ww) -gt $maxX) { $maxX = $x + $ww }
      if (($y + $hh) -gt $maxY) { $maxY = $y + $hh }
    }
    if ($words.Count -eq 0) { $minX = 0; $minY = 0; $maxX = 0; $maxY = 0 }
    [void]$lines.Add([pscustomobject]@{ text = $l.Text; x = $minX; y = $minY; w = ($maxX - $minX); h = ($maxY - $minY); words = [object[]]$words.ToArray() })
  }
  [pscustomobject]@{ ok = $true; width = $bmp.PixelWidth; height = $bmp.PixelHeight; lines = [object[]]$lines.ToArray() } | ConvertTo-Json -Depth 6 -Compress
} catch {
  [pscustomobject]@{ ok = $false; error = $_.Exception.Message } | ConvertTo-Json -Compress
}
