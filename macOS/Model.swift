import Foundation
#if canImport(CoreGraphics)
import CoreGraphics
#endif


struct Preferences: Codable {
    static let unit = CGRect(x: 0, y: 0, width: 1, height: 1)
    var main = unit
    var slots = Array<CGRect?>(repeating: nil, count: 4)
    var shown = Array(repeating: false, count: 4)
    var zoom: CGFloat = 1
    var focus = CGPoint(x: 0.5, y: 0.5)
    var pinned = false
    var window: CGRect?
    var valid: Bool {
        guard slots.count == 4, shown.count == 4 else { return false }
        guard zoom >= 0.25, zoom <= 8 else { return false }
        guard Self.validCrop(main) else { return false }
        for case let crop? in slots {
            if !Self.validCrop(crop) { return false }
        }
        return true
    }

    private static func validCrop(_ crop: CGRect) -> Bool {
        guard crop.width > 0, crop.height > 0 else { return false }
        guard crop.minX >= 0, crop.minY >= 0 else { return false }
        return crop.maxX <= 1.000001 && crop.maxY <= 1.000001
    }

    mutating func setZoom(_ value: CGFloat) {
        zoom = min(8, max(0.25, value))
        if zoom <= 1 { focus = CGPoint(x: 0.5, y: 0.5) }
    }

    // All coordinates use AppKit's bottom-left origin.
    static func project(_ box: CGRect, _ into: CGRect) -> CGRect {
        CGRect(x: into.minX + box.minX * into.width, y: into.minY + box.minY * into.height,
               width: box.width * into.width, height: box.height * into.height)
    }
    static func normalized(_ box: CGRect, in frame: CGRect) -> CGRect {
        CGRect(x: (box.minX-frame.minX)/frame.width, y: (box.minY-frame.minY)/frame.height,
               width: box.width/frame.width, height: box.height/frame.height).intersection(unit)
    }
    static func fit(_ source: CGRect, _ cell: CGRect, scale: CGFloat = 1) -> CGRect {
        let factor = min(cell.width/source.width, cell.height/source.height) * scale
        let w = source.width * factor, h = source.height * factor
        return CGRect(x: cell.midX-w/2, y: cell.midY-h/2, width: w, height: h)
    }
    func layout(_ frame: CGRect, _ bounds: CGRect) -> [(src: CGRect, dst: CGRect)] {
        let half = bounds.width/2
        var rows: [CGFloat] = [0,0]
        for i in 0..<4 where shown[i] {
            guard let box = slots[i] else { continue }
            let a = Self.project(box, frame)
            rows[i/2] = min(bounds.height/5, max(rows[i/2], half*a.height/a.width))
        }
        let center = CGRect(x: 0, y: rows[1], width: bounds.width, height: bounds.height-rows[0]-rows[1])
        let side = 1/max(zoom,1)
        let crop = CGRect(x: min(1-side,max(0,focus.x-side/2)), y: min(1-side,max(0,focus.y-side/2)),
                          width: side, height: side)
        let src = Self.project(crop, Self.project(main, frame))
        var result = [(src: src, dst: Self.fit(src,center,scale:min(1,zoom)))]
        for i in 0..<4 where shown[i] {
            guard let box = slots[i] else { continue }
            let r = Self.project(box, frame)
            let cell = CGRect(x: i%2 == 0 ? 0 : half, y: i<2 ? bounds.height-rows[0] : 0,
                              width: half, height: rows[i/2])
            result.append((src:r, dst:Self.fit(r,cell)))
        }
        return result
    }
}
