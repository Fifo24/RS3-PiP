import AppKit

final class Picker: NSView {
    var image: NSImage!
    var selection = CGRect.zero
    var label = ""
    var finish: ((CGRect?) -> Void)?
    private var start = CGPoint.zero
    private var old = CGRect.zero
    private var edges = 0
    private var picture: CGRect { Preferences.fit(CGRect(origin: .zero,size:image.size),bounds.insetBy(dx:10,dy:28)) }
    override var acceptsFirstResponder: Bool { true }
    override func draw(_ dirtyRect: NSRect) {
        NSColor.black.setFill()
        bounds.fill()
        let box = picture
        image.draw(in:box)
        let r = Preferences.project(selection,box)
        let shade = NSBezierPath(rect:box)
        shade.append(NSBezierPath(rect:r))
        shade.windingRule = .evenOdd
        NSColor.black.withAlphaComponent(0.45).setFill()
        shade.fill()
        if !r.isEmpty {
            let path = NSBezierPath(rect:r)
            NSColor.cyan.setStroke()
            path.lineWidth = 2
            path.stroke()
            NSColor.white.setFill()
            for x in [r.minX,r.midX,r.maxX] {
                for y in [r.minY,r.midY,r.maxY] where x != r.midX || y != r.midY {
                    CGRect(x:x-3,y:y-3,width:6,height:6).fill()
                }
            }
        }
        let title = label + "    •    Drag to select, move or resize    •    Return to apply    •    Esc to cancel    •    Delete to redraw"
        (title as NSString).draw(at:CGPoint(x:12,y:6),withAttributes:[.foregroundColor:NSColor.white,.font:NSFont.systemFont(ofSize:12)])
    }
    override func mouseDown(with event: NSEvent) {
        start = convert(event.locationInWindow,from:nil)
        old = Preferences.project(selection,picture)
        edges = 16
        if !old.isEmpty && old.insetBy(dx:-6,dy:-6).contains(start) {
            edges = 0
            if abs(old.minX-start.x)<6 { edges |= 1 } else if abs(old.maxX-start.x)<6 { edges |= 2 }
            if abs(old.minY-start.y)<6 { edges |= 4 } else if abs(old.maxY-start.y)<6 { edges |= 8 }
            if event.clickCount == 2 { apply() }
        }
    }
    override func mouseDragged(with event: NSEvent) {
        let b = picture, p = convert(event.locationInWindow,from:nil)
        let dx = p.x-start.x, dy = p.y-start.y
        var r = old
        if edges == 16 {
            r = CGRect(x:min(start.x,p.x),y:min(start.y,p.y),width:abs(dx),height:abs(dy)).intersection(b)
        } else if edges == 0 {
            r.origin.x = min(b.maxX-r.width,max(b.minX,old.minX+dx))
            r.origin.y = min(b.maxY-r.height,max(b.minY,old.minY+dy))
        } else {
            let l = edges & 1 == 0 ? old.minX : max(b.minX,old.minX+dx)
            let h = edges & 2 == 0 ? old.maxX : min(b.maxX,old.maxX+dx)
            let d = edges & 4 == 0 ? old.minY : max(b.minY,old.minY+dy)
            let u = edges & 8 == 0 ? old.maxY : min(b.maxY,old.maxY+dy)
            guard h-l >= 8, u-d >= 8 else { return }
            r = CGRect(x:l,y:d,width:h-l,height:u-d)
        }
        if !r.isNull && r.width >= 8 && r.height >= 8 {
            selection = Preferences.normalized(r,in:b)
            needsDisplay = true
        }
    }
    func apply() { if !selection.isEmpty { finish?(selection) } }
    override func keyDown(with event: NSEvent) {
        switch event.keyCode {
        case 36,76: apply()
        case 53: finish?(nil)
        case 51,117: selection = .zero; needsDisplay = true
        default: super.keyDown(with:event)
        }
    }
    override func rightMouseDown(with event: NSEvent) { finish?(nil) }
}
