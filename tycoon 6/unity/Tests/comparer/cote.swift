// cote <web.png> <unity.png> <sortie.png> [x y w h] : côte à côte (web à gauche) et écart moyen
import AppKit
let a=CommandLine.arguments
func im(_ p:String)->CGImage{let s=CGImageSourceCreateWithURL(URL(fileURLWithPath:p) as CFURL,nil)!;return CGImageSourceCreateImageAtIndex(s,0,nil)!}
var A=im(a[1]),B=im(a[2])
if a.count>7{let r=CGRect(x:Double(a[4])!,y:Double(a[5])!,width:Double(a[6])!,height:Double(a[7])!);A=A.cropping(to:r)!;let k=Double(B.width)/Double(im(a[1]).width);B=B.cropping(to:CGRect(x:r.minX*k,y:r.minY*k,width:r.width*k,height:r.height*k))!}
let w=A.width,h=A.height,cs=CGColorSpaceCreateDeviceRGB()
func px(_ i:CGImage)->[UInt8]{var d=[UInt8](repeating:0,count:w*h*4);let c=CGContext(data:&d,width:w,height:h,bitsPerComponent:8,bytesPerRow:w*4,space:cs,bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!;c.draw(i,in:CGRect(x:0,y:0,width:w,height:h));return d}
let p=px(A),q=px(B);var t=0,g=0;for i in 0..<w*h{let e=(0..<3).map{abs(Int(p[i*4+$0])-Int(q[i*4+$0]))}.max()!;t+=e;if e>40{g+=1}}
print("\(a[2]) \(B.width)x\(B.height) écart moyen \(String(format:"%.2f",Double(t)/Double(w*h))) ; pixels très différents \(String(format:"%.2f",Double(g)*100/Double(w*h))) %")
let c=CGContext(data:nil,width:w*2+12,height:h,bitsPerComponent:8,bytesPerRow:0,space:cs,bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
c.setFillColor(CGColor(red:1,green:0,blue:1,alpha:1));c.fill(CGRect(x:0,y:0,width:w*2+12,height:h));c.draw(A,in:CGRect(x:0,y:0,width:w,height:h));c.draw(B,in:CGRect(x:w+12,y:0,width:w,height:h))
let o=CGImageDestinationCreateWithURL(URL(fileURLWithPath:a[3]) as CFURL,"public.png" as CFString,1,nil)!;CGImageDestinationAddImage(o,c.makeImage()!,nil);CGImageDestinationFinalize(o)
