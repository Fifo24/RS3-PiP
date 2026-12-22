import Foundation
#if canImport(CoreGraphics)
import CoreGraphics
#endif

func inside(_ outer: CGRect, _ inner: CGRect) -> Bool {
    inner.minX >= outer.minX-0.000001 && inner.minY >= outer.minY-0.000001 &&
    inner.maxX <= outer.maxX+0.000001 && inner.maxY <= outer.maxY+0.000001
}
var count = 0
for mask in 0..<16 {
    var p = Preferences()
    p.main = CGRect(x:0.1,y:0.2,width:0.7,height:0.65)
    p.focus = CGPoint(x:0.96,y:0.02)
    p.pinned = true
    p.window = CGRect(x:-1200,y:30,width:480,height:202)
    for i in 0..<4 {
        p.shown[i] = mask & (1<<i) != 0
        p.slots[i] = CGRect(x:CGFloat(i)/4,y:0.08,width:0.2,height:0.05)
    }
    for i in 0...500 {
        p.focus = CGPoint(x:0.96,y:0.02)
        p.setZoom(CGFloat(pow(2.0,Double(i-200)/100)))
        let data = try JSONEncoder().encode(p)
        let s = try JSONDecoder().decode(Preferences.self,from:data)
        precondition(s.valid && s.slots == p.slots && s.shown == p.shown && s.pinned && s.window == p.window)
        precondition(s.focus == p.focus && s.zoom == p.zoom && s.main == p.main)
        let bounds = CGRect(x:0,y:0,width:160+i,height:100+(i%183))
        let frame = CGRect(x:0,y:0,width:3440,height:1440)
        let parts = s.layout(frame,bounds)
        precondition(parts.count == mask.nonzeroBitCount+1)
        precondition(inside(Preferences.project(s.main,frame),parts[0].src))
        for (j,part) in parts.enumerated() {
            precondition(inside(bounds,part.dst))
            precondition(inside(frame,part.src))
            for other in parts.prefix(j) {
                precondition(!other.dst.intersects(part.dst.insetBy(dx:0.001,dy:0.001)))
            }
        }
        count += 1
    }
}
print("Passed \(count) layout and preference round trips")


// Reject malformed settings without losing support for unused slots.
var bad = Preferences()
precondition(bad.valid)
bad.slots[2] = CGRect(x: 0.9, y: 0, width: 0.2, height: 0.3)
precondition(!bad.valid)
bad.slots[2] = nil
bad.main = .zero
precondition(!bad.valid)
bad.main = Preferences.unit
bad.zoom = 8.1
precondition(!bad.valid)
print("Passed settings validation checks")
