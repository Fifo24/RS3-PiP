import AppKit
import ScreenCaptureKit

final class FloatingPanel: NSPanel {
    override var canBecomeKey: Bool { true }
}

final class Controller: NSObject, NSApplicationDelegate, NSMenuDelegate {
    var prefs = Preferences()
    let panel = FloatingPanel(contentRect:CGRect(x:0,y:0,width:480,height:202),
                              styleMask:[.borderless,.nonactivatingPanel], backing:.buffered,defer:false)
    let preview = Preview()
    var status: NSStatusItem!
    let menu = NSMenu()
    var note = "Waiting for RuneScape"
    let names = ["Top left","Top right","Bottom left","Bottom right"]
    let capture = Capture()
    var stream: SCStream?
    var game: SCWindow?
    var candidates: [SCWindow] = []
    var preferred: CGWindowID?
    var searching = false
    var pickerWindow: NSWindow?
    var sliderTitle: NSMenuItem?
    var timer: Timer?
    var permission = false
    var tracking = false
    let key = "rs3pip.settings.v1"

    func applicationDidFinishLaunching(_ notification: Notification) {
        if let data = UserDefaults.standard.data(forKey:key),
           let saved = try? JSONDecoder().decode(Preferences.self,from:data), saved.valid { prefs = saved }
        panel.isReleasedWhenClosed = false
        panel.level = .floating
        panel.hidesOnDeactivate = false
        panel.collectionBehavior = [.canJoinAllSpaces,.fullScreenAuxiliary]
        panel.hasShadow = false
        panel.isRestorable = false
        panel.contentView = preview
        preview.owner = self
        place(prefs.window)
        status = NSStatusBar.system.statusItem(withLength:NSStatusItem.squareLength)
        if let icon = NSImage(named:NSImage.Name("NSApplicationIcon"))?.copy() as? NSImage {
            icon.size = NSSize(width:19,height:19)
            status.button?.image = icon
        } else { status.button?.title = "R" }
        status.button?.toolTip = "RS3 PiP"
        menu.delegate = self
        status.menu = menu
        preview.menu = menu
        capture.frame = { [weak self] source,image in
            guard let self = self, self.stream === source else { return }
            self.preview.image = image
            self.note = "Live · RuneScape"
            self.visibility()
        }
        capture.stopped = { [weak self] source,message in
            guard let self = self, self.stream === source else { return }
            self.disconnect()
            self.note = message
        }
        NSWorkspace.shared.notificationCenter.addObserver(self,selector:#selector(changed(_:)),
            name:NSWorkspace.didActivateApplicationNotification,object:nil)
        permission = CGPreflightScreenCaptureAccess() || CGRequestScreenCaptureAccess()
        scan()
        timer = Timer.scheduledTimer(withTimeInterval:2,repeats:true) { [weak self] _ in self?.scan() }
    }

    func place(_ saved: CGRect?) {
        guard let screen = NSScreen.screens.first else { return }
        let work = NSScreen.screens.first(where: { $0.visibleFrame.intersects(saved ?? .zero) })?.visibleFrame ?? screen.visibleFrame
        var r = saved ?? CGRect(x:work.maxX-498,y:work.minY+18,width:480,height:202)
        r.size.width = min(work.width,max(160,r.width))
        r.size.height = min(work.height,max(100,r.height))
        r.origin.x = min(work.maxX-r.width,max(work.minX,r.minX))
        r.origin.y = min(work.maxY-r.height,max(work.minY,r.minY))
        panel.setFrame(r,display:true)
    }
    func save() {
        prefs.window = panel.frame
        if let data = try? JSONEncoder().encode(prefs) { UserDefaults.standard.set(data,forKey:key) }
        preview.needsDisplay = true
    }
    func applicationWillTerminate(_ notification: Notification) {
        timer?.invalidate()
        save()
        disconnect()
    }
    func disconnect() {
        let old = stream
        stream = nil
        game = nil
        preview.image = nil
        panel.orderOut(nil)
        old?.stopCapture(completionHandler:{ _ in })
    }
    func scan() {
        guard !searching, pickerWindow == nil, !tracking else { return }
        guard permission else { note = "Allow screen recording, then relaunch"; return }
        searching = true
        SCShareableContent.getExcludingDesktopWindows(true,onScreenWindowsOnly:true) { [weak self] content,error in
            DispatchQueue.main.async {
                guard let self = self else { return }
                self.searching = false
                guard self.pickerWindow == nil, !self.tracking else { return }
                guard let content = content else {
                    self.disconnect()
                    self.note = error?.localizedDescription ?? "Cannot access windows"
                    return
                }
                self.refresh(content.windows)
            }
        }
    }
    func refresh(_ windows: [SCWindow]) {
        candidates = windows.filter { w in
            guard let app = w.owningApplication, w.windowLayer == 0,
                  w.frame.width >= 300, w.frame.height >= 180 else { return false }
            let name = app.applicationName.lowercased()
            let exe = NSRunningApplication(processIdentifier:app.processID)?.executableURL?.lastPathComponent.lowercased() ?? ""
            return name == "runescape" || name == "runescape 3" || name == "rs2client" || exe == "rs2client"
        }.sorted { $0.frame.width*$0.frame.height > $1.frame.width*$1.frame.height }
        guard let target = candidates.first(where: { $0.windowID == preferred }) ?? candidates.first else {
            disconnect()
            note = "Waiting for RuneScape · windowed mode"
            return
        }
        if game?.windowID == target.windowID && game?.frame.size == target.frame.size && stream != nil {
            visibility()
            return
        }
        disconnect()
        do {
            let next = try capture.make(target)
            game = target
            stream = next
            note = "Connecting…"
            next.startCapture(completionHandler:{ [weak self,weak next] error in
                guard let error = error else { return }
                DispatchQueue.main.async {
                    guard let self = self, let next = next, self.stream === next else { return }
                    self.disconnect()
                    self.note = error.localizedDescription
                }
            })
        } catch { note = error.localizedDescription }
    }
    @objc func changed(_ note: Notification) { visibility() }
    func visibility() {
        guard !tracking else { return }
        guard pickerWindow == nil, preview.image != nil, let pid = game?.owningApplication?.processID,
              prefs.pinned || NSWorkspace.shared.frontmostApplication?.processIdentifier != pid else {
            panel.orderOut(nil)
            return
        }
        if !panel.isVisible { panel.orderFrontRegardless() }
    }
    func activateGame() {
        guard let pid = game?.owningApplication?.processID else { return }
        _ = NSRunningApplication(processIdentifier:pid)?.activate(options:[])
    }
    func zoom(_ factor: CGFloat) {
        prefs.setZoom(factor)
        sliderTitle?.title = zoomText
        save()
    }
    var zoomText: String { "Zoom · \(Int((prefs.zoom*100).rounded()))%" }

    func select(_ indices: [Int]) {
        guard pickerWindow == nil, let image = preview.image, let screen = NSScreen.main,
              let index = indices.first else { return }
        panel.orderOut(nil)
        let editor = NSWindow(contentRect:screen.visibleFrame,styleMask:[.titled,.closable],
                              backing:.buffered,defer:false)
        editor.isReleasedWhenClosed = false
        editor.isRestorable = false
        editor.setFrame(screen.visibleFrame,display:false)
        editor.title = "RS3 PiP — Select region"
        let picker = Picker()
        picker.image = image
        picker.label = index < 0 ? "Main view" : names[index]
        picker.selection = index < 0 ? (prefs.main == Preferences.unit ? .zero : prefs.main) : (prefs.slots[index] ?? .zero)
        picker.finish = { [weak self] box in
            guard let self = self else { return }
            self.pickerWindow?.orderOut(nil)
            self.pickerWindow = nil
            if let box = box {
                if index < 0 { self.prefs.main = box; self.zoom(1) }
                else { self.prefs.slots[index] = box; self.prefs.shown[index] = true }
                self.save()
                if indices.count>1 { self.select(Array(indices.dropFirst())); return }
            }
            self.visibility()
        }
        editor.contentView = picker
        pickerWindow = editor
        editor.delegate = self
        NSApp.activate()
        editor.makeKeyAndOrderFront(nil)
        editor.makeFirstResponder(picker)
    }
    @discardableResult
    func add(_ m: NSMenu,_ title: String,_ id: Int, checked: Bool = false, enabled: Bool = true) -> NSMenuItem {
        m.autoenablesItems = false
        let item = NSMenuItem(title:title,action:#selector(command(_:)),keyEquivalent:"")
        item.target = self
        item.tag = id
        item.state = checked ? .on : .off
        item.isEnabled = enabled
        m.addItem(item)
        return item
    }
    func sub(_ parent: NSMenu,_ title: String) -> NSMenu {
        let item = NSMenuItem(title:title,action:nil,keyEquivalent:"")
        let m = NSMenu(title:title)
        item.submenu = m
        parent.addItem(item)
        return m
    }
    func menuWillOpen(_ menu: NSMenu) { tracking = true }
    func menuDidClose(_ menu: NSMenu) {
        tracking = false
        DispatchQueue.main.async { self.visibility() }
    }
    func menuNeedsUpdate(_ menu: NSMenu) {
        menu.removeAllItems()
        let live = preview.image != nil
        add(menu,note,0,enabled:false)
        add(menu,permission ? "Refresh game window" : "Request screen recording access",1)
        if candidates.count>1 {
            let list = sub(menu,"Game window")
            for (i,w) in candidates.enumerated() {
                add(list,"\(w.title ?? "RuneScape") · \(w.windowID)",100+i,checked:w.windowID == game?.windowID)
            }
        }
        menu.addItem(.separator())
        add(menu,"Select / edit region…",2,enabled:live)
        add(menu,"Show full game",3)
        let indicators = sub(menu,"Indicators")
        for i in 0..<4 {
            let slot = sub(indicators,names[i])
            add(slot,"Select / edit region…",10+i,enabled:live)
            add(slot,"Visible",20+i,checked:prefs.shown[i],enabled:prefs.slots[i] != nil)
            add(slot,"Clear",30+i,enabled:prefs.slots[i] != nil)
        }
        add(indicators,"Select four in order…",4,enabled:live)
        add(indicators,"Hide all",5)
        add(indicators,"Show configured",6)
        add(menu,"Keep PiP visible in game",7,checked:prefs.pinned)
        sliderTitle = add(menu,zoomText,0,enabled:false)
        let slider = NSSlider(value:log2(Double(prefs.zoom)),minValue:-2,maxValue:3,target:self,action:#selector(slide(_:)))
        slider.frame = CGRect(x:14,y:4,width:212,height:22)
        slider.isContinuous = true
        let host = NSView(frame:CGRect(x:0,y:0,width:240,height:30))
        host.addSubview(slider)
        let holder = NSMenuItem()
        holder.view = host
        menu.addItem(holder)
        add(menu,"Fit selection (100%)",8)
        add(menu,"Reset window position and size",9)
        menu.addItem(.separator())
        add(menu,"Quit RS3 PiP",99).keyEquivalent = "q"
    }
    @objc func slide(_ sender: NSSlider) { zoom(CGFloat(pow(2.0,sender.doubleValue))) }
    @objc func command(_ item: NSMenuItem) {
        let id = item.tag
        switch id {
        case 1:
            permission = CGPreflightScreenCaptureAccess() || CGRequestScreenCaptureAccess()
            disconnect()
            DispatchQueue.main.async { self.scan() }
        case 2: select([-1])
        case 3: prefs.main = Preferences.unit; zoom(1)
        case 4: select([0,1,2,3])
        case 5,6: prefs.shown = prefs.slots.map { id == 6 && $0 != nil }
        case 7: prefs.pinned.toggle()
        case 8: zoom(1)
        case 9: place(nil)
        case 10...13: select([id-10])
        case 20...23: prefs.shown[id-20].toggle()
        case 30...33: prefs.slots[id-30] = nil; prefs.shown[id-30] = false
        case 99: NSApp.terminate(nil); return
        case 100...:
            guard candidates.indices.contains(id-100) else { return }
            preferred = candidates[id-100].windowID
            DispatchQueue.main.async { self.scan() }
        default: break
        }
        save()
        visibility()
    }
}
extension Controller: NSWindowDelegate {
    func windowShouldClose(_ sender: NSWindow) -> Bool {
        if sender === pickerWindow { (sender.contentView as? Picker)?.finish?(nil); return false }
        return true
    }
}

let app = NSApplication.shared
let controller = Controller()
app.setActivationPolicy(.accessory)
app.delegate = controller
app.run()
