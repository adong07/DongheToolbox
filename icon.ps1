
# ICO packaging for the supplied avatar. Keep its original PNG untouched.
Add-Type -AssemblyName System.Drawing
$src=[Drawing.Bitmap]::FromFile("$PSScriptRoot\ui\avatar.png")
$images=@(256,128,64,48,32,24,16)
$stream=[IO.MemoryStream]::new()
$out=[IO.BinaryWriter]::new($stream)
$out.Write([uint16]0)
$out.Write([uint16]1)
$out.Write([uint16]$images.Count)
$offset=6+16*$images.Count
$buffers=@()
foreach($n in $images){
 $bitmap=[Drawing.Bitmap]::new($n,$n)
 $paint=[Drawing.Graphics]::FromImage($bitmap)
 $paint.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
 $paint.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
 $paint.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
 $portrait=[Drawing.Drawing2D.GraphicsPath]::new()
 $corner=[float]($n*0.44)
 foreach($arc in @(@(0,0,180),@(($n-$corner),0,270),@(($n-$corner),($n-$corner),0),@(0,($n-$corner),90))){
   $portrait.AddArc([float]$arc[0],[float]$arc[1],$corner,$corner,[float]$arc[2],90)
 }
 $portrait.CloseFigure()
 $paint.SetClip($portrait)
 $side=[float]($src.Width*0.58)
 $paint.DrawImage($src,[Drawing.RectangleF]::new(0,0,$n,$n),[Drawing.RectangleF]::new($src.Width*0.234,0,$side,$side),[Drawing.GraphicsUnit]::Pixel)
 $paint.Dispose()
 $buf=[IO.MemoryStream]::new()
 $bitmap.Save($buf,[Drawing.Imaging.ImageFormat]::Png)
 $bytes=$buf.ToArray()
 if($n -eq 256){[IO.File]::WriteAllBytes("$PSScriptRoot\ui\avatarIcon.png",$bytes)}
 $buffers+=,$bytes
 $out.Write([byte[]]@(($n%256),($n%256),0,0,1,0,32,0))
 $out.Write([int]$bytes.Length)
 $out.Write([int]$offset)
 $offset+=$bytes.Length
 $buf.Dispose()
 $bitmap.Dispose()
 $portrait.Dispose()
}
foreach($bytes in $buffers){$out.Write([byte[]]$bytes)}
$out.Flush()
[IO.File]::WriteAllBytes("$PSScriptRoot\ui\donghe.ico",$stream.ToArray())
$out.Dispose()
$src.Dispose()
