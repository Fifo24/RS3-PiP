import AppKit
import ScreenCaptureKit
import CoreMedia
import CoreImage
import CoreVideo

final class Capture: NSObject, SCStreamOutput, SCStreamDelegate {
    private let context = CIContext(options:[.cacheIntermediates:false])
    private let queue = DispatchQueue(label:"RS3PiP.frames")
    private let gate = DispatchSemaphore(value:1)
    var frame: ((SCStream,NSImage) -> Void)?
    var stopped: ((SCStream,String) -> Void)?

    func stream(_ stream: SCStream, didStopWithError error: Error) {
        DispatchQueue.main.async { self.stopped?(stream,error.localizedDescription) }
    }
    func stream(_ stream: SCStream, didOutputSampleBuffer sample: CMSampleBuffer, of type: SCStreamOutputType) {
        guard type == .screen, sample.isValid,
              let info = CMSampleBufferGetSampleAttachmentsArray(sample,createIfNecessary:false) as? [[SCStreamFrameInfo:Any]],
              let state = info.first?[.status] as? Int, state == SCFrameStatus.complete.rawValue,
              let buffer = sample.imageBuffer, gate.wait(timeout:.now()) == .success else { return }
        let ci = CIImage(cvPixelBuffer:buffer)
        guard let cg = context.createCGImage(ci,from:ci.extent) else { gate.signal(); return }
        DispatchQueue.main.async {
            defer { self.gate.signal() }
            self.frame?(stream,NSImage(cgImage:cg,size:NSSize(width:CGFloat(cg.width),height:CGFloat(cg.height))))
        }
    }
    func make(_ win: SCWindow) throws -> SCStream {
        let filter = SCContentFilter(desktopIndependentWindow:win)
        let config = SCStreamConfiguration()
        let ratio = min(CGFloat(filter.pointPixelScale),4096/max(1,win.frame.width),2304/max(1,win.frame.height))
        config.width = max(2,Int(win.frame.width*ratio))
        config.height = max(2,Int(win.frame.height*ratio))
        config.minimumFrameInterval = CMTime(value:1,timescale:15)
        config.showsCursor = false
        config.ignoreShadowsSingleWindow = true
        config.capturesAudio = false
        config.queueDepth = 3
        config.pixelFormat = kCVPixelFormatType_32BGRA
        let stream = SCStream(filter:filter,configuration:config,delegate:self)
        try stream.addStreamOutput(self,type:.screen,sampleHandlerQueue:queue)
        return stream
    }
}
