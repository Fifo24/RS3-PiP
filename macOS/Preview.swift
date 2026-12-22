import AppKit

final class Preview: NSView {
    weak var owner: Controller?
    var image: NSImage? { didSet { needsDisplay = true } }
    private var start = CGPoint.zero
    private var original = CGRect.zero
    private var drag = false
    private var edge = 0
    override func draw(_ dirtyRect: NSRect) {
        NSColor.black.setFill()
        bounds.fill()
        guard let img = image, let app = owner else { return }
        let source = CGRect(origin:.zero,size:img.size)
        for part in app.prefs.layout(source,bounds) {
            img.draw(in:part.dst,from:part.src,operation:.copy,fraction:1)
        }
    }
    override func mouseDown(with event: NSEvent) {
        guard let panel = window else { return }
        start = NSEvent.mouseLocation
        original = panel.frame
        drag = false
        let p = convert(event.locationInWindow,from:nil)
        edge = p.x<8 ? 1 : (p.x>bounds.width-8 ? 2 : 0)
        edge |= p.y<8 ? 4 : (p.y>bounds.height-8 ? 8 : 0)
    }
    override func mouseDragged(with event: NSEvent) {
        let p = NSEvent.mouseLocation
        let x = p.x-start.x, y = p.y-start.y
        guard drag || abs(x)+abs(y)>4 else { return }
        drag = true
        var r = original
        if edge == 0 { r = r.offsetBy(dx:x,dy:y) }
        if edge & 1 != 0 { r.size.width = max(160,original.width-x); r.origin.x = original.maxX-r.width }
        if edge & 2 != 0 { r.size.width = max(160,original.width+x) }
        if edge & 4 != 0 { r.size.height = max(100,original.height-y); r.origin.y = original.maxY-r.height }
        if edge & 8 != 0 { r.size.height = max(100,original.height+y) }
        window?.setFrame(r,display:true)
        needsDisplay = true
    }
    override func mouseUp(with event: NSEvent) {
        if drag { owner?.save() }
        else if edge == 0 { owner?.activateGame() }
    }
    override func scrollWheel(with event: NSEvent) {
        guard let app = owner, let image = image else { return }
        let point = convert(event.locationInWindow,from:nil)
        let full = CGRect(origin:.zero,size:image.size)
        let main = Preferences.project(app.prefs.main,full)
        let part = app.prefs.layout(full,bounds)[0]
        guard part.dst.contains(point) else { return }
        let delta = event.scrollingDeltaY * (event.hasPreciseScrollingDeltas ? 0.012 : 0.2)
        let z = max(0.25,min(8,app.prefs.zoom * CGFloat(pow(2.0,Double(delta)))))
        if z>app.prefs.zoom {
            let u = (point.x-part.dst.minX)/part.dst.width
            let v = (point.y-part.dst.minY)/part.dst.height
            let px = (part.src.minX-main.minX+u*part.src.width)/main.width
            let py = (part.src.minY-main.minY+v*part.src.height)/main.height
            app.prefs.focus = CGPoint(x:px+(0.5-u)/z,y:py+(0.5-v)/z)
        }
        app.zoom(z)
    }
}
