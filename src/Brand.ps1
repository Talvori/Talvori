Add-Type -AssemblyName System.Drawing
$bitmap=[Drawing.Bitmap]::new(512,512)
$graphics=[Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode='AntiAlias'
function New-InkBrush($hex){[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$hex"))}
$path=[Drawing.Drawing2D.GraphicsPath]::new()
$path.AddArc(0,0,228,228,180,90)
$path.AddArc(284,0,228,228,270,90)
$path.AddArc(284,284,228,228,0,90)
$path.AddArc(0,284,228,228,90,90)
$graphics.FillPath((New-InkBrush '103F3B'),$path)
$graphics.FillEllipse((New-InkBrush 'FFB760'),315,74,111,111)
$graphics.FillPolygon((New-InkBrush 'A0F6CC'),[Drawing.Point[]]@('38,390','211,92','292,233','245,314','211,254','132,390'))
$graphics.FillPolygon((New-InkBrush '50C7AA'),[Drawing.Point[]]@('233,390','282,390','345,281','407,390','479,390','345,197','233,390'))
$bitmap.Save("$PSScriptRoot/mark.png",[Drawing.Imaging.ImageFormat]::Png)
$writer=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot/Talvori.ico"))
$sizes=16,24,32,48,64,128,256
$writer.Write([int16]0);$writer.Write([int16]1);$writer.Write([int16]$sizes.Length)
$offset=6+16*$sizes.Length
$frames=@()
foreach($n in $sizes){
 $frame=[Drawing.Bitmap]::new($n,$n)
 $g=[Drawing.Graphics]::FromImage($frame)
 $g.InterpolationMode='HighQualityBicubic'
 $g.DrawImage($bitmap,0,0,$n,$n)
 $stream=[IO.MemoryStream]::new()
 $frame.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
 $frames+=,($stream.ToArray())
 $writer.Write([byte]($n%256));$writer.Write([byte]($n%256));$writer.Write([int16]0)
 $writer.Write([int16]1);$writer.Write([int16]32);$writer.Write([int]$stream.Length);$writer.Write([int]$offset)
 $offset+=$stream.Length
 $stream.Dispose();$g.Dispose();$frame.Dispose()
}
foreach($bytes in $frames){$writer.Write($bytes)}
$writer.Dispose();$graphics.Dispose();$bitmap.Dispose()

