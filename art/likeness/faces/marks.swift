import Foundation; import Vision; import AppKit
// marks <pictures...>: face landmarks in pixels from the top left, as JSON lines.
for p in CommandLine.arguments.dropFirst() {
 guard let d=NSImage(contentsOfFile:p)?.tiffRepresentation, let r=NSBitmapImageRep(data:d), let c=r.cgImage else { print("{\"file\":\"\(p)\"}"); continue }
 let q=VNDetectFaceLandmarksRequest(); q.usesCPUOnly=true; try? VNImageRequestHandler(cgImage:c,options:[:]).perform([q]); let W=CGFloat(c.width),H=CGFloat(c.height)
 var all=[[String:Any]]()
 for f in q.results ?? [] { guard let l=f.landmarks else {continue}
  let g:[(String,VNFaceLandmarkRegion2D?)]=[("contour",l.faceContour),("leftEye",l.leftEye),("rightEye",l.rightEye),("leftBrow",l.leftEyebrow),("rightBrow",l.rightEyebrow),("nose",l.nose),("crest",l.noseCrest),("median",l.medianLine),("lips",l.outerLips),("inner",l.innerLips),("pupilL",l.leftPupil),("pupilR",l.rightPupil)]
  var m=[String:Any](); for (n,v) in g { if let v=v { m[n]=v.pointsInImage(imageSize:CGSize(width:W,height:H)).map{[round(Double($0.x)*10)/10,round(Double(H-$0.y)*10)/10]} } }
  m["yaw"]=f.yaw?.doubleValue ?? 0; m["pitch"]=f.pitch?.doubleValue ?? 0; m["roll"]=f.roll?.doubleValue ?? 0; m["sure"]=Double(f.confidence); all.append(m) }
 print(String(data:try! JSONSerialization.data(withJSONObject:["file":p,"w":Double(W),"h":Double(H),"faces":all]),encoding:.utf8)!)
}
