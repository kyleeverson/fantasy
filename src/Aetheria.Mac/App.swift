import AppKit
import UniformTypeIdentifiers
import Darwin

func text(_ value: String, size: CGFloat = 13, color: NSColor = .labelColor) -> NSTextField {
    let label = NSTextField(wrappingLabelWithString: value)
    label.font = .systemFont(ofSize: size)
    label.textColor = color
    label.setContentCompressionResistancePriority(.defaultLow, for: .horizontal)
    return label
}

func stack(_ views: [NSView] = [], horizontal: Bool = false) -> NSStackView {
    let result = NSStackView(views: views)
    result.orientation = horizontal ? .horizontal : .vertical
    result.alignment = horizontal ? .centerY : .leading
    result.spacing = 10
    return result
}

/// A rounded horizontal meter for virtues and vitality, with an optional threshold tick.
class MeterBar: NSView {
    let label: String
    private(set) var value = 0
    private(set) var maximum = 1
    private(set) var color: NSColor = .systemGreen
    var marker: Int?
    var dimmed = false

    init(label: String, height: CGFloat = 8) {
        self.label = label
        super.init(frame: .zero)
        translatesAutoresizingMaskIntoConstraints = false
        heightAnchor.constraint(equalToConstant: height).isActive = true
        setContentHuggingPriority(.defaultLow, for: .horizontal)
        setAccessibilityElement(true)
        setAccessibilityRole(.progressIndicator)
        setAccessibilityLabel(label)
    }

    required init?(coder: NSCoder) { fatalError("init(coder:) is not supported") }

    func update(value: Int, maximum: Int, color: NSColor, detail: String = "") {
        self.maximum = max(maximum, 1)
        self.value = min(max(value, 0), self.maximum)
        self.color = color
        setAccessibilityValue("\(self.value) of \(self.maximum)\(detail)")
        setAccessibilityMinValue(0)
        setAccessibilityMaxValue(self.maximum)
        needsDisplay = true
    }

    override func draw(_ dirtyRect: NSRect) {
        let radius = bounds.height / 2
        NSColor(hex: "#0F1A13").setFill()
        NSBezierPath(roundedRect: bounds, xRadius: radius, yRadius: radius).fill()
        let fill = NSRect(x: 0, y: 0, width: bounds.width * CGFloat(value) / CGFloat(maximum), height: bounds.height)
        if fill.width > 0 {
            (dimmed ? color.withAlphaComponent(0.7) : color).setFill()
            NSBezierPath(roundedRect: fill, xRadius: radius, yRadius: radius).fill()
        }
        if let marker = marker {
            let markerX = (bounds.width * CGFloat(marker) / CGFloat(maximum)).rounded()
            NSColor(hex: "#E8DDB5").withAlphaComponent(0.75).setFill()
            NSRect(x: markerX, y: 0, width: 1, height: bounds.height).fill()
        }
        NSColor(hex: "#3B5142").setStroke()
        let border = NSBezierPath(roundedRect: bounds.insetBy(dx: 0.5, dy: 0.5), xRadius: radius, yRadius: radius)
        border.lineWidth = 1
        border.stroke()
    }
}

final class VirtueProgressBar: MeterBar {
    static let maximum = 100
    static let awakening = 60
    let virtueName: String

    init(name: String, value: Int, color: NSColor, awakened: Bool, height: CGFloat = 8) {
        virtueName = name
        super.init(label: "\(name) virtue", height: height)
        marker = Self.awakening
        dimmed = !awakened
        update(value: value, maximum: Self.maximum, color: color, detail: awakened ? ", awakened" : "")
        toolTip = "\(name): \(self.value) / \(Self.maximum). Meditate at \(Self.awakening) with the seal to awaken."
    }

    required init?(coder: NSCoder) { fatalError("init(coder:) is not supported") }
}

extension MeterBar {
    func update(value hp: Int, maxHp: Int, poisoned: Bool) {
        update(value: hp, maximum: maxHp, color: poisoned ? NSColor(hex: "#9CC25A") : vitalityColor(hp, maxHp),
               detail: poisoned ? ", poisoned" : "")
    }
}

func toneColor(_ tone: String) -> NSColor {
    NSColor(hex: ["danger": "#D6A28D", "warning": "#D4B77D", "good": "#A7C6A0", "loot": "#D0BD83", "muted": "#8A9F7B"][tone] ?? "#BDCAA9")
}

/// Messages the engine added this turn. The engine keeps only the newest 60, so older ones may have dropped off the front.
func appendedMessages(from old: [Message], to new: [Message]) -> [Message] {
    for dropped in 0..<old.count {
        let kept = old.dropFirst(dropped)
        if kept.count <= new.count, zip(kept, new).allSatisfy({ $0 == $1 }) { return Array(new.dropFirst(kept.count)) }
    }
    return Array(new.suffix(4))
}

func meterRow(_ title: NSTextField, _ value: NSTextField, _ bar: MeterBar) -> NSStackView {
    title.setContentHuggingPriority(.init(1), for: .horizontal)
    value.alignment = .right
    value.textColor = .secondaryLabelColor
    value.setContentHuggingPriority(.required, for: .horizontal)
    value.setContentCompressionResistancePriority(.required, for: .horizontal)
    let labels = stack([title, value], horizontal: true)
    let row = stack([labels, bar])
    row.spacing = 4
    labels.widthAnchor.constraint(equalTo: row.widthAnchor).isActive = true
    bar.widthAnchor.constraint(equalTo: row.widthAnchor).isActive = true
    return row
}

let aetherColor = NSColor(hex: "#6FA8DC")
let experienceColor = NSColor(hex: "#E5CC83")

/// Green when healthy, amber when wounded, red when near defeat.
func vitalityColor(_ hp: Int, _ maxHp: Int) -> NSColor {
    let ratio = Double(hp) / Double(max(maxHp, 1))
    return NSColor(hex: ratio > 0.5 ? "#7FB069" : ratio > 0.25 ? "#D4B77D" : "#D6735F")
}

func virtueRow(name: String, value: Int, color: NSColor, awakened: Bool, size: CGFloat = 12, barHeight: CGFloat = 8, compact: Bool = false) -> (NSStackView, VirtueProgressBar) {
    let title = text(name + (awakened ? " ✦" : ""), size: size, color: color)
    title.setContentHuggingPriority(.init(1), for: .horizontal)
    let score = text("\(value) / \(VirtueProgressBar.maximum)", size: size, color: .secondaryLabelColor)
    score.alignment = .right
    score.setContentHuggingPriority(.required, for: .horizontal)
    score.setContentCompressionResistancePriority(.required, for: .horizontal)
    let bar = VirtueProgressBar(name: name, value: value, color: color, awakened: awakened, height: barHeight)
    if compact {
        title.setContentCompressionResistancePriority(.required, for: .horizontal)
        let row = stack([title, bar, score], horizontal: true)
        row.spacing = 6
        title.widthAnchor.constraint(equalToConstant: 72).isActive = true
        score.widthAnchor.constraint(equalToConstant: 22).isActive = true
        score.stringValue = "\(value)"
        return (row, bar)
    }
    let labels = stack([title, score], horizontal: true)
    let row = stack([labels, bar])
    row.spacing = 4
    labels.widthAnchor.constraint(equalTo: row.widthAnchor).isActive = true
    bar.widthAnchor.constraint(equalTo: row.widthAnchor).isActive = true
    return (row, bar)
}

final class FlippedDocument: NSView {
    override var isFlipped: Bool { true }
}

final class BackgroundStack: NSStackView {
    override func draw(_ dirtyRect: NSRect) {
        NSColor(hex: "#18271E").setFill()
        dirtyRect.fill()
        super.draw(dirtyRect)
    }
}

final class NotesStack: NSStackView {
    override func addArrangedSubview(_ view: NSView) {
        super.addArrangedSubview(view)
        view.widthAnchor.constraint(lessThanOrEqualTo: widthAnchor).isActive = true
    }
}

final class ActionButton: NSButton {
    private let handler: () -> Void
    init(_ title: String, _ handler: @escaping () -> Void) {
        self.handler = handler
        super.init(frame: .zero)
        self.title = title
        bezelStyle = .rounded
        target = self
        action = #selector(invoke)
        contentTintColor = NSColor(hex: "#E5CC83")
        bezelColor = NSColor(hex: "#344E3A")
        attributedTitle = NSAttributedString(string: title, attributes: [.foregroundColor: NSColor(hex: "#E5CC83")])
        setContentCompressionResistancePriority(.required, for: .horizontal)
    }
    required init?(coder: NSCoder) { fatalError("Not supported") }
    @objc private func invoke() { handler() }
}

final class AtlasPicker: NSPopUpButton {
    private let handler: (Int) -> Void
    init(_ titles: [String], handler: @escaping (Int) -> Void) {
        self.handler = handler
        super.init(frame: .zero, pullsDown: false)
        addItems(withTitles: titles)
        target = self
        action = #selector(changed)
    }
    required init?(coder: NSCoder) { fatalError("Not supported") }
    @objc private func changed() { handler(indexOfSelectedItem) }
}

final class FieldWindow: NSWindow, NSWindowDelegate {
    let body = NotesStack()
    private var finished = false
    var interactionLocked = false
    init(title: String, owner: NSWindow, width: CGFloat = 700, height: CGFloat = 580) {
        super.init(contentRect: NSRect(x: 0, y: 0, width: width, height: height),
                   styleMask: [.titled, .closable, .resizable], backing: .buffered, defer: false)
        self.title = title
        isReleasedWhenClosed = false
        delegate = self
        minSize = NSSize(width: 460, height: 320)
        body.orientation = .vertical
        body.alignment = .leading
        body.spacing = 12
        let close = ActionButton("Close") { [weak self] in self?.finish() }
        close.keyEquivalent = "\u{1b}"
        let content = scrolling(body)
        let root = stack([content, close])
        root.edgeInsets = NSEdgeInsets(top: 18, left: 20, bottom: 18, right: 20)
        contentView = root
        content.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -40).isActive = true
        body.addArrangedSubview(text(title, size: 25, color: NSColor(hex: "#E5CC83")))
        appearance = NSAppearance(named: .darkAqua)
        setFrameOrigin(NSPoint(x: owner.frame.midX - width / 2, y: owner.frame.midY - height / 2))
    }
    @discardableResult
    func present() -> NSApplication.ModalResponse {
        makeKeyAndOrderFront(nil)
        let response = NSApp.runModal(for: self)
        orderOut(nil)
        return response
    }
    func finish() {
        guard !finished, !interactionLocked else { return }
        finished = true
        NSApp.stopModal()
        orderOut(nil)
    }
    func windowShouldClose(_ sender: NSWindow) -> Bool { finish(); return false }
}

func scrolling(_ content: NSStackView) -> NSScrollView {
    let scroll = NSScrollView()
    scroll.hasVerticalScroller = true
    scroll.scrollerStyle = .overlay
    scroll.drawsBackground = false
    content.translatesAutoresizingMaskIntoConstraints = false
    let document = FlippedDocument()
    document.translatesAutoresizingMaskIntoConstraints = false
    document.addSubview(content)
    scroll.documentView = document
    NSLayoutConstraint.activate([
        content.topAnchor.constraint(equalTo: document.topAnchor, constant: 8),
        content.leadingAnchor.constraint(equalTo: document.leadingAnchor, constant: 4),
        content.trailingAnchor.constraint(equalTo: document.trailingAnchor, constant: -12),
        content.bottomAnchor.constraint(equalTo: document.bottomAnchor, constant: -8),
        document.widthAnchor.constraint(equalTo: scroll.contentView.widthAnchor)
    ])
    return scroll
}

final class GameWindow: NSWindow {
    var handleKey: ((NSEvent) -> Bool)?
    override func keyDown(with event: NSEvent) {
        if handleKey?(event) != true { super.keyDown(with: event) }
    }
}

final class Application: NSObject, NSApplicationDelegate, NSWindowDelegate {
    private var window: GameWindow!
    private var engine: Engine?
    private let engineQueue = DispatchQueue(label: "Aetheria.Engine")
    private var lockDescriptor: Int32 = -1
    private var busy = false
    private var blocked = false
    private var state: GameState?
    private var map: GameMap?
    private var catalog: Catalog?
    private var smoke = CommandLine.arguments.contains("--smoke-test")
    private var smokeStep = 0
    private var smokeDungeonOrigin = (x: 0, y: 0)
    private var smokeDungeonFacing: DungeonDirection = .north
    private var smokeDown = (x: 0, y: 0)
    private var smokePanels: Set<String> = []
    private var smokeDirectory: URL?
    private var saveDirectory: URL!
    private let mapView = MapView()
    private let location = text("", size: 22, color: NSColor(hex: "#E5CC83"))
    private let coordinates = text("")
    private let hero = text("", size: 16)
    private let statistics = text("")
    private let objective = text("")
    private let status = text("Loading journey...", size: 11, color: .secondaryLabelColor)
    private let vitalityValue = text("")
    private let vitalityBar = MeterBar(label: "Your vitality")
    private let aetherValue = text("")
    private let aetherBar = MeterBar(label: "Your aether")
    private let experienceValue = text("")
    private let experienceBar = MeterBar(label: "Experience toward next level")
    private let combatAetherValue = text("")
    private let combatAetherBar = MeterBar(label: "Your aether", height: 6)
    private var wanderer: NSStackView!
    private var combat: NSStackView!
    private let combatHero = text("", size: 14)
    private let combatHeroValue = text("")
    private let combatHeroBar = MeterBar(label: "Your vitality", height: 10)
    private let foe = text("", size: 14, color: NSColor(hex: "#DCA0B3"))
    private let foeValue = text("")
    private let foeBar = MeterBar(label: "Enemy vitality", height: 10)
    private let foeDetail = text("", size: 11, color: .secondaryLabelColor)
    private let combatLog = stack()
    private var battleLog: [(message: Message, latest: Bool)] = []
    private var previousMessages: [Message] = []
    private let virtues = stack()
    private var virtueBars: [VirtueProgressBar] = []
    private let messages = stack()
    private var logScroll: NSScrollView!
    private var chronicle: NSStackView!
    private var chronicleButton: ActionButton!
    private var chronicleMenuItem: NSMenuItem!
    private var primary: ActionButton!
    private var secondary: ActionButton!
    private var retreat: ActionButton!
    private var directionButtons: [ActionButton] = []

    func applicationDidFinishLaunching(_ notification: Notification) {
        do {
            if smoke {
                let directory = FileManager.default.temporaryDirectory.appendingPathComponent("Aetheria-smoke-\(UUID().uuidString)")
                smokeDirectory = directory
                saveDirectory = directory
            } else {
                saveDirectory = try FileManager.default.url(for: .applicationSupportDirectory, in: .userDomainMask,
                    appropriateFor: nil, create: true).appendingPathComponent("Aetheria/saves")
            }
            try FileManager.default.createDirectory(at: saveDirectory, withIntermediateDirectories: true)
            lockDescriptor = open(saveDirectory.appendingPathComponent(".journey.lock").path, O_CREAT | O_RDWR, S_IRUSR | S_IWUSR)
            guard lockDescriptor >= 0 else {
                throw EngineError.unavailable("Cannot open the journey lock: \(String(cString: strerror(errno))).")
            }
            guard flock(lockDescriptor, LOCK_EX | LOCK_NB) == 0 else {
                throw EngineError.unavailable("The saved journey is in use, or its lock could not be acquired. Close any other copy of Aetheria and try again.")
            }
            engine = try Engine(saveDirectory: saveDirectory)
            buildWindow()
            buildMenu()
            NSApp.activate(ignoringOtherApps: true)
            window.makeKeyAndOrderFront(nil)
            request(Request(operation: "load"))
        } catch {
            if smoke { failSmoke(error.localizedDescription) }
            alert("Aetheria cannot start", error.localizedDescription)
            NSApp.terminate(nil)
        }
    }

    private func buildWindow() {
        let area = NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1280, height: 850)
        window = GameWindow(contentRect: NSRect(x: 0, y: 0, width: min(1240, area.width - 40), height: min(830, area.height - 60)),
            styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        window.title = "Aetheria: The Eightfold Path"
        window.minSize = NSSize(width: min(940, area.width - 40), height: min(640, area.height - 60))
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.backgroundColor = NSColor(hex: "#18271E")
        window.appearance = NSAppearance(named: .darkAqua)
        window.center()
        window.handleKey = { [weak self] in self?.key($0) ?? false }
        mapView.onKey = window.handleKey
        mapView.onTile = { [weak self] x, y in self?.selectTile(x, y) }
        let vitality = meterRow(text("Vitality"), vitalityValue, vitalityBar)
        let aether = meterRow(text("Aether"), aetherValue, aetherBar)
        let experience = meterRow(text("Experience"), experienceValue, experienceBar)
        wanderer = stack([text("THE WANDERER", size: 11, color: .secondaryLabelColor), hero, vitality, aether, experience, statistics,
            ActionButton("Character") { [weak self] in self?.panel("character") }])
        combatLog.spacing = 6
        let heroMeter = meterRow(combatHero, combatHeroValue, combatHeroBar)
        let combatAether = meterRow(text("Aether", size: 11, color: .secondaryLabelColor), combatAetherValue, combatAetherBar)
        heroMeter.addArrangedSubview(combatAether)
        combatAether.widthAnchor.constraint(equalTo: heroMeter.widthAnchor).isActive = true
        let foeMeter = meterRow(foe, foeValue, foeBar)
        combat = stack([text("IN BATTLE", size: 11, color: NSColor(hex: "#D6A28D")), heroMeter, foeMeter, foeDetail,
            text("BLOW BY BLOW", size: 11, color: .secondaryLabelColor), combatLog])
        combat.spacing = 12
        combat.isHidden = true
        let sidebar = stack([wanderer, combat, text("THE EIGHTFOLD PATH", size: 11, color: .secondaryLabelColor), virtues])
        sidebar.widthAnchor.constraint(equalToConstant: 190).isActive = true
        for view in [wanderer!, combat!, vitality, aether, experience, heroMeter, foeMeter, foeDetail, combatLog] {
            view.widthAnchor.constraint(equalTo: sidebar.widthAnchor).isActive = true
        }
        let sidebarScroll = scrolling(sidebar)
        sidebarScroll.widthAnchor.constraint(equalToConstant: 206).isActive = true
        logScroll = scrolling(messages)
        chronicle = stack([text("THE CHRONICLE", size: 11, color: .secondaryLabelColor), logScroll!])
        chronicle.widthAnchor.constraint(equalToConstant: 235).isActive = true
        logScroll.widthAnchor.constraint(equalTo: chronicle.widthAnchor).isActive = true
        let center = stack([location, coordinates, mapView])
        mapView.translatesAutoresizingMaskIntoConstraints = false
        mapView.widthAnchor.constraint(equalTo: center.widthAnchor).isActive = true
        mapView.heightAnchor.constraint(greaterThanOrEqualToConstant: 240).isActive = true
        let columns = stack([sidebarScroll, center, chronicle], horizontal: true)
        columns.alignment = .top
        columns.distribution = .fill
        for column in [sidebarScroll, center, chronicle!] {
            column.heightAnchor.constraint(equalTo: columns.heightAnchor).isActive = true
        }
        logScroll.bottomAnchor.constraint(equalTo: chronicle.bottomAnchor).isActive = true
        primary = ActionButton("Interact [E]") { [weak self] in
            guard let self = self else { return }
            self.act(GameAction(command: self.state?.battle == nil ? "interact" : "attack"))
        }
        secondary = ActionButton("Camp [R]") { [weak self] in
            guard let self = self else { return }
            self.act(GameAction(command: self.state?.battle == nil ? "camp" : "guard"))
        }
        retreat = ActionButton("Retreat [F]") { [weak self] in self?.act(GameAction(command: "flee")) }
        chronicleButton = ActionButton("Hide Chronicle") { [weak self] in self?.toggleChronicle() }
        let actions = stack([primary!, secondary!, retreat!,
            ActionButton("Spells [C]") { [weak self] in self?.panel("spells") },
            ActionButton("Draught [1]") { [weak self] in self?.act(GameAction(command: "potion", target: "health")) },
            ActionButton("Aether [2]") { [weak self] in self?.act(GameAction(command: "potion", target: "ether")) }], horizontal: true)
        directionButtons = [
            ActionButton("North") { [weak self] in self?.navigate("north") },
            ActionButton("West") { [weak self] in self?.navigate("west") },
            ActionButton("South") { [weak self] in self?.navigate("south") },
            ActionButton("East") { [weak self] in self?.navigate("east") }
        ]
        let directions = stack(directionButtons + [
            ActionButton("Atlas [M]") { [weak self] in self?.panel("atlas") },
            ActionButton("Journal [J]") { [weak self] in self?.panel("journal") },
            ActionButton("Virtues [V]") { [weak self] in self?.panel("path") },
            chronicleButton!], horizontal: true)
        let root = BackgroundStack(views: [
            columns, actions, directions, objective, status
        ])
        root.orientation = .vertical
        root.alignment = .leading
        root.spacing = 10
        root.edgeInsets = NSEdgeInsets(top: 16, left: 20, bottom: 14, right: 20)
        window.contentView = root
        for view in [columns, objective] {
            view.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -40).isActive = true
        }
        center.setContentHuggingPriority(.defaultLow, for: .horizontal)
        mapView.setContentHuggingPriority(.defaultLow, for: .vertical)
        columns.setContentHuggingPriority(.defaultLow, for: .vertical)
        setChronicleVisible(smoke || !UserDefaults.standard.bool(forKey: "chronicleHidden"), persist: false)
    }

    private func buildMenu() {
        let main = NSMenu()
        func submenu(_ title: String) -> NSMenu {
            let item = NSMenuItem(title: title, action: nil, keyEquivalent: "")
            let menu = NSMenu(title: title)
            item.submenu = menu; main.addItem(item)
            return menu
        }
        func item(_ menu: NSMenu, _ title: String, _ action: Selector, _ key: String = "", shift: Bool = false) {
            let item = NSMenuItem(title: title, action: action, keyEquivalent: key)
            item.target = self
            if shift { item.keyEquivalentModifierMask = [.command, .shift] }
            menu.addItem(item)
        }
        let app = submenu("Aetheria")
        item(app, "About Aetheria", #selector(about))
        app.addItem(.separator())
        let hide = NSMenuItem(title: "Hide Aetheria", action: #selector(NSApplication.hide(_:)), keyEquivalent: "h")
        app.addItem(hide)
        app.addItem(.separator())
        item(app, "Quit Aetheria", #selector(quit), "q")
        let journey = submenu("Journey")
        item(journey, "New Journey...", #selector(newJourney), "n")
        item(journey, "Import Saved Journey...", #selector(importJourney), "o")
        item(journey, "Export Saved Journey...", #selector(exportJourney), "s", shift: true)
        item(journey, "Reload Saved Journey", #selector(reload), "r")
        item(journey, "Show Save Folder", #selector(showSaves))
        let edit = submenu("Edit")
        for (title, selector, key) in [("Cut", #selector(NSText.cut(_:)), "x"),
                                     ("Copy", #selector(NSText.copy(_:)), "c"),
                                     ("Paste", #selector(NSText.paste(_:)), "v"),
                                     ("Select All", #selector(NSText.selectAll(_:)), "a")] {
            edit.addItem(NSMenuItem(title: title, action: selector, keyEquivalent: key))
        }
        let view = submenu("Field Notes")
        for name in ["Spells", "Atlas", "Journal", "Bestiary", "Path", "Character", "Help"] {
            let entry = NSMenuItem(title: name, action: #selector(openField(_:)), keyEquivalent: "")
            entry.representedObject = name.lowercased(); entry.target = self; view.addItem(entry)
        }
        let display = submenu("View")
        chronicleMenuItem = NSMenuItem(title: "Show Chronicle", action: #selector(toggleChronicle), keyEquivalent: "l")
        chronicleMenuItem.target = self
        chronicleMenuItem.state = chronicle.isHidden ? .off : .on
        display.addItem(chronicleMenuItem)
        let windows = submenu("Window")
        windows.addItem(NSMenuItem(title: "Minimize", action: #selector(NSWindow.performMiniaturize(_:)), keyEquivalent: "m"))
        windows.addItem(NSMenuItem(title: "Zoom", action: #selector(NSWindow.performZoom(_:)), keyEquivalent: ""))
        NSApp.windowsMenu = windows
        NSApp.mainMenu = main
    }

    private func setChronicleVisible(_ visible: Bool, persist: Bool = true) {
        chronicle.isHidden = !visible
        chronicleButton.attributedTitle = NSAttributedString(string: visible ? "Hide Chronicle" : "Show Chronicle",
                                                             attributes: [.foregroundColor: NSColor(hex: "#E5CC83")])
        chronicleMenuItem?.state = visible ? .on : .off
        if persist && !smoke { UserDefaults.standard.set(!visible, forKey: "chronicleHidden") }
    }

    @objc private func toggleChronicle() {
        setChronicleVisible(chronicle.isHidden)
    }

    private func request(_ command: Request, completion: ((Bool) -> Void)? = nil) {
        guard !busy, let engine = engine else { return }
        busy = true
        status.stringValue = command.operation == "export" ? "Exporting journey..." : "Saving journey..."
        engineQueue.async { [self] in
            let result = Result { try engine.send(command) }
            RunLoop.main.perform(inModes: [.common, .modalPanel]) { [self] in
                busy = false
                switch result {
                case .success(let response):
                    if let nextMap = response.map, nextMap.kind == "dungeon",
                       (map?.id != nextMap.id || ["load", "import", "new"].contains(command.operation)), let next = response.state {
                        let tiles = nextMap.tiles.map(Array.init)
                        mapView.facing = [DungeonDirection.south, .east, .north, .west].first { direction in
                            let step = direction.vector
                            let x = next.x + step.x, y = next.y + step.y
                            return x >= 0 && y >= 0 && x < nextMap.width && y < nextMap.height
                                && !["#", "H", "~", "^", "%"].contains(tiles[y][x])
                        } ?? .north
                    }
                    state = response.state
                    map = response.map
                    if let content = response.catalog { catalog = content }
                    blocked = false
                    refresh(objective: response.objective ?? "", continuing: command.operation == "action")
                    status.stringValue = command.operation == "export" ? "Journey exported." : "Journey saved on this Mac."
                    if let completion = completion { completion(true) }
                    else if smoke { advanceSmoke() }
                    else { resolveDialogue() }
                case .failure(let error):
                    if smoke { failSmoke(error.localizedDescription) }
                    if command.operation != "export" { blocked = true }
                    status.stringValue = blocked ? "Gameplay paused. Use Journey > Reload, Import, or New Journey." : "Export failed."
                    completion?(false)
                    alert("Journey needs attention", error.localizedDescription + (blocked ? "\n\nGameplay is paused to protect your save." : ""))
                }
            }
        }
    }

    private func act(_ action: GameAction) {
        guard !busy, !blocked, state != nil else { return }
        request(Request(operation: "action", action: action))
    }

    private func refresh(objective value: String, continuing: Bool = false) {
        guard let state = state, let map = map, let catalog = catalog else { return }
        let h = state.hero
        hero.stringValue = "\(h.name)\nLevel \(h.level) / \(state.won ? "Lightkeeper" : "Wayfarer")"
        vitalityValue.stringValue = "\(h.hp) / \(h.maxHp)"
        vitalityBar.update(value: h.hp, maxHp: h.maxHp, poisoned: h.poisoned)
        aetherValue.stringValue = "\(h.mana) / \(h.maxMana)"
        aetherBar.update(value: h.mana, maximum: h.maxMana, color: aetherColor)
        experienceValue.stringValue = "\(h.xp) / \(h.level * 35)"
        experienceBar.update(value: h.xp, maximum: h.level * 35, color: experienceColor, detail: " toward level \(h.level + 1)")
        experienceBar.toolTip = "\(h.level * 35 - h.xp) experience until level \(h.level + 1)"
        statistics.stringValue = """
        \(h.gold) gold / \(h.food) rations
        Attack \(h.attack) / Defense \(h.defense)
        \(h.potions) draughts / \(h.ether) vials
        \(h.poisoned ? "POISONED - seek healing" : "")
        """
        location.stringValue = map.name
        objective.stringValue = value
        virtues.arrangedSubviews.forEach { virtues.removeArrangedSubview($0); $0.removeFromSuperview() }
        virtueBars.removeAll()
        for virtue in catalog.virtues {
            let realm = catalog.realms.first { $0.virtue == virtue.id }
            let awakened = realm.map { state.flags.contains("attuned:\($0.id)") } ?? false
            let (row, bar) = virtueRow(name: virtue.name, value: h.virtues[virtue.id] ?? 0, color: NSColor(hex: virtue.color), awakened: awakened, compact: true)
            virtues.addArrangedSubview(row)
            row.widthAnchor.constraint(equalTo: virtues.widthAnchor).isActive = true
            virtueBars.append(bar)
        }
        messages.arrangedSubviews.forEach { messages.removeArrangedSubview($0); $0.removeFromSuperview() }
        // Most recent messages appear first, so no scrolling is needed after a turn.
        for message in state.messages.suffix(35).reversed() {
            let label = text(message.text, size: 12, color: toneColor(message.tone))
            messages.addArrangedSubview(label)
            label.widthAnchor.constraint(equalTo: messages.widthAnchor).isActive = true
        }
        refreshBattle(state, catalog, continuing: continuing)
        primary.attributedTitle = NSAttributedString(string: state.battle == nil ? "Interact [E]" : "Strike [Space]",
            attributes: [.foregroundColor: NSColor(hex: "#E5CC83")])
        secondary.attributedTitle = NSAttributedString(string: state.battle == nil ? "Camp [R]" : "Guard [G]",
            attributes: [.foregroundColor: NSColor(hex: "#E5CC83")])
        retreat.isEnabled = state.battle != nil
        mapView.state = state; mapView.map = map; mapView.needsDisplay = true
        updateNavigation()
        window.makeFirstResponder(mapView)
    }

    private func updateNavigation() {
        guard let map = map, let state = state else { return }
        let dungeon = map.kind == "dungeon"
        let titles = dungeon ? ["Forward", "Turn Left", "Back", "Turn Right"] : ["North", "West", "South", "East"]
        for (button, title) in zip(directionButtons, titles) {
            button.attributedTitle = NSAttributedString(string: title, attributes: [.foregroundColor: NSColor(hex: "#E5CC83")])
        }
        let facing = dungeon ? " / Facing \(mapView.facing.name)" : ""
        let nearby = map.entities.filter {
            !state.flags.contains("removed:\($0.id)") && abs($0.x - state.x) + abs($0.y - state.y) <= 1
        }.sorted { abs($0.x - state.x) + abs($0.y - state.y) < abs($1.x - state.x) + abs($1.y - state.y) }.first
        coordinates.stringValue = "Day \(state.day) / [\(state.x), \(state.y)]\(facing) / "
            + (nearby.map { "\($0.name) - E to interact" } ?? map.kind.capitalized)
        mapView.setAccessibilityLabel("\(map.name), position \(state.x), \(state.y)\(facing). "
            + (dungeon ? "Up and down move; left and right turn. Use the minimap to select nearby objects." : "Move with arrow keys or WASD.")
            + " E to interact.")
    }

    private func navigate(_ direction: String) {
        guard !busy, !blocked, let state = state, state.dialogue == nil else { return }
        if map?.kind == "dungeon" {
            guard state.battle == nil else { return }
            if direction == "west" || direction == "east" {
                mapView.facing = mapView.facing.turned(direction == "west" ? -1 : 1)
                mapView.needsDisplay = true
                updateNavigation()
                return
            }
            let vector = mapView.facing.vector
            let sign = direction == "north" ? 1 : -1
            act(GameAction(command: "move", dx: vector.x * sign, dy: vector.y * sign))
        } else {
            let vector = ["north": (0, -1), "west": (-1, 0), "south": (0, 1), "east": (1, 0)][direction]!
            act(GameAction(command: "move", dx: vector.0, dy: vector.1))
        }
    }

    private func refreshBattle(_ state: GameState, _ catalog: Catalog, continuing: Bool) {
        let added = continuing ? appendedMessages(from: previousMessages, to: state.messages) : []
        previousMessages = state.messages
        let fight = state.battle
        let creature = fight.flatMap { fight in catalog.creatures.first { $0.id == fight.creatureId } }
        wanderer.isHidden = fight != nil
        combat.isHidden = fight == nil
        guard let fight = fight else { battleLog.removeAll(); return }
        let h = state.hero
        combatHero.stringValue = h.name
        combatHeroValue.stringValue = "\(h.hp) / \(h.maxHp)"
        combatHeroBar.update(value: h.hp, maxHp: h.maxHp, poisoned: h.poisoned)
        combatAetherValue.stringValue = "\(h.mana) / \(h.maxMana)"
        combatAetherBar.update(value: h.mana, maximum: h.maxMana, color: aetherColor)
        let name = creature?.name ?? fight.creatureId
        foe.stringValue = (fight.boss ? "Guardian: " : "") + name
        foe.textColor = NSColor(hex: creature?.color ?? "#DCA0B3")
        foeValue.stringValue = "\(fight.hp) / \(fight.maxHp)"
        foeBar.setAccessibilityLabel("\(name) vitality")
        foeBar.update(value: fight.hp, maximum: fight.maxHp, color: vitalityColor(fight.hp, fight.maxHp))
        var detail = ["Weak to \(creature?.weakness ?? "nothing")"]
        if fight.ward > 0 { detail.append("Ward \(fight.ward)") }
        if fight.chilled > 0 { detail.append("Chilled \(fight.chilled)") }
        if h.poisoned { detail.append("You are poisoned") }
        foeDetail.stringValue = detail.joined(separator: " / ")
        if !added.isEmpty {
            battleLog = battleLog.map { ($0.message, false) } + added.map { ($0, true) }
            battleLog = Array(battleLog.suffix(8))
        }
        combatLog.arrangedSubviews.forEach { combatLog.removeArrangedSubview($0); $0.removeFromSuperview() }
        if battleLog.isEmpty {
            combatLog.addArrangedSubview(text("Choose Strike, Guard, a spell, or Retreat.", size: 12, color: .secondaryLabelColor))
        }
        // Newest blows first; earlier rounds fade so the latest exchange stands out.
        for entry in battleLog.reversed() {
            let label = text(entry.message.text, size: 12, color: toneColor(entry.message.tone).withAlphaComponent(entry.latest ? 1 : 0.55))
            combatLog.addArrangedSubview(label)
            label.widthAnchor.constraint(equalTo: combatLog.widthAnchor).isActive = true
        }
    }

    private func resolveDialogue() {
        guard let dialogue = state?.dialogue, !blocked else { return }
        let notes = FieldWindow(title: dialogue.title, owner: window)
        notes.body.addArrangedSubview(text(dialogue.speaker, size: 17, color: .secondaryLabelColor))
        let dialogueText = text(dialogue.text, size: 16)
        notes.body.addArrangedSubview(dialogueText)
        var result = GameAction(command: "close")
        for choice in dialogue.choices {
            notes.body.addArrangedSubview(ActionButton(choice.text) { [weak self, weak notes] in
                guard let self = self, let notes = notes, !notes.interactionLocked else { return }
                if ["buy:food", "buy:potion", "buy:ether"].contains(choice.id) {
                    notes.interactionLocked = true
                    for case let button as ActionButton in notes.body.arrangedSubviews { button.isEnabled = false }
                    self.request(Request(operation: "action", action: GameAction(command: "choose", choice: choice.id))) { [weak self, weak notes] success in
                        guard let self = self, let notes = notes else { return }
                        notes.interactionLocked = false
                        if success, let updated = self.state?.dialogue {
                            dialogueText.stringValue = updated.text
                            for case let button as ActionButton in notes.body.arrangedSubviews { button.isEnabled = true }
                        } else {
                            notes.finish()
                        }
                    }
                    return
                }
                result = GameAction(command: "choose", choice: choice.id)
                notes.finish()
            })
        }
        notes.present()
        if !blocked { act(result) }
    }

    private func key(_ event: NSEvent) -> Bool {
        if event.modifierFlags.intersection([.command, .control, .option]).isEmpty == false { return false }
        if busy || NSApp.modalWindow != nil { return false }
        let character = event.charactersIgnoringModifiers?.lowercased() ?? ""
        let directions = [123: "west", 124: "east", 125: "south", 126: "north"]
        let letterDirections = ["w": "north", "s": "south", "a": "west", "d": "east"]
        if let direction = directions[Int(event.keyCode)] ?? letterDirections[character] {
            if !event.isARepeat || map?.kind != "dungeon" || direction == "north" || direction == "south" {
                navigate(direction)
            }
            return true
        }
        let action: GameAction?
        switch event.keyCode {
        case 96: reload(); return true
        case 122: panel("help"); return true
        default:
            switch character {
            case "e", " ": action = GameAction(command: state?.battle == nil ? "interact" : "attack")
            case "r": action = GameAction(command: "camp")
            case "g": action = GameAction(command: "guard")
            case "f": action = GameAction(command: "flee")
            case "1": action = GameAction(command: "potion", target: "health")
            case "2": action = GameAction(command: "potion", target: "ether")
            default:
                let panels = ["m": "atlas", "j": "journal", "c": "spells", "b": "bestiary", "v": "path"]
                if let name = panels[character] { panel(name); return true }
                return false
            }
        }
        if let action = action, !event.isARepeat || action.command == "move" { act(action) }
        return true
    }

    private func selectTile(_ x: Int, _ y: Int) {
        guard let state = state, let map = map, state.battle == nil,
              x >= 0, y >= 0, x < map.width, y < map.height else { return }
        if let entity = map.entities.first(where: { $0.x == x && $0.y == y && !state.flags.contains("removed:\($0.id)") }),
           abs(x - state.x) + abs(y - state.y) <= 1 {
            act(GameAction(command: "interact", target: entity.id))
        } else if x == state.x && y == state.y { act(GameAction(command: "interact")) }
        else if abs(x - state.x) > abs(y - state.y) { act(GameAction(command: "move", dx: x > state.x ? 1 : -1)) }
        else { act(GameAction(command: "move", dy: y > state.y ? 1 : -1)) }
    }

    @objc private func openField(_ sender: NSMenuItem) { panel(sender.representedObject as? String ?? "help") }

    private func atlasLocations(_ realm: Realm, map: GameMap, explored: Set<Int>) -> [String] {
        var locations: [String] = []
        if explored.contains(realm.y * map.width + realm.x) {
            locations.append("\(realm.city) [\(realm.x), \(realm.y)]")
        }
        if explored.contains(realm.dungeonY * map.width + realm.dungeonX) {
            locations.append("\(realm.dungeon) [\(realm.dungeonX), \(realm.dungeonY)]")
        }
        return locations
    }

    private func panel(_ name: String) {
        guard !busy, NSApp.modalWindow == nil else { return }
        guard let state = state, let catalog = catalog, !blocked else {
            alert("Journey not loaded", "Use Journey > Reload, Import, or New Journey to continue.")
            return
        }
        let title = ["spells": "The Grimoire", "atlas": "Atlas of the Verdant Reach", "journal": "The Chronicle",
                     "bestiary": "Creatures of the Reach", "path": "The Eightfold Path", "character": state.hero.name][name] ?? "A Traveler's Field Guide"
        let notes = FieldWindow(title: title, owner: window, width: name == "atlas" ? 850 : 700)
        var selectedSpell: String?
        switch name {
        case "spells":
            notes.body.addArrangedSubview(text("Aether: \(state.hero.mana)/\(state.hero.maxMana). Each combat spell gives your opponent a turn."))
            for spell in catalog.spells {
                notes.body.addArrangedSubview(text("\(spell.name) / \(spell.element) / Level \(spell.level)", size: 19))
                notes.body.addArrangedSubview(text(spell.description))
                let button = ActionButton("Cast / \(spell.cost) aether") { [weak notes] in
                    selectedSpell = spell.id
                    notes?.finish()
                }
                button.isEnabled = state.hero.level >= spell.level && state.hero.mana >= spell.cost
                    && !(state.battle == nil && ["fire", "frost", "radiant", "aether", "protection"].contains(spell.element))
                    && !(state.battle != nil && spell.id == "recall")
                notes.body.addArrangedSubview(button)
            }
        case "atlas":
            let atlas = MapView()
            atlas.atlas = true; atlas.map = catalog.atlas; atlas.state = state
            let visited = catalog.dungeons.filter { map in
                (state.explored[map.id] ?? []).contains { $0 >= 0 && $0 < map.width * map.height }
            }.sorted { $0.name == $1.name ? $0.floor < $1.floor : $0.name < $1.name }
            var dungeonNames: [String] = []
            for floor in visited where !dungeonNames.contains(floor.name) { dungeonNames.append(floor.name) }
            let thumbnails = stack()
            let sidebar = scrolling(thumbnails)
            sidebar.widthAnchor.constraint(equalToConstant: 150).isActive = true
            sidebar.heightAnchor.constraint(equalToConstant: 440).isActive = true
            sidebar.isHidden = true
            let mapRow = stack([atlas, sidebar], horizontal: true)
            mapRow.alignment = .top
            var mapWidth: NSLayoutConstraint?
            var aspect: NSLayoutConstraint?
            weak var pickerRef: AtlasPicker?
            var thumbnailDungeon = ""
            var requestedFloor: String?
            let picker = AtlasPicker(["Overworld"] + dungeonNames) { index in
                guard index >= 0 && index <= dungeonNames.count else { return }
                let selected: GameMap
                if index == 0 {
                    selected = catalog.atlas
                } else {
                    let floors = visited.filter { $0.name == dungeonNames[index - 1] }
                    guard let floor = floors.first(where: { $0.id == requestedFloor })
                            ?? floors.first(where: { $0.id == state.mapId }) ?? floors.first else { return }
                    selected = floor
                }
                requestedFloor = nil
                atlas.map = selected
                aspect?.isActive = false
                aspect = atlas.heightAnchor.constraint(equalTo: atlas.widthAnchor, multiplier: CGFloat(selected.height) / CGFloat(selected.width))
                aspect?.isActive = true
                let isDungeon = selected.kind == "dungeon"
                sidebar.isHidden = !isDungeon
                mapWidth?.isActive = false
                mapWidth = atlas.widthAnchor.constraint(equalTo: mapRow.widthAnchor, constant: isDungeon ? -160 : 0)
                mapWidth?.isActive = true
                if isDungeon && thumbnailDungeon != selected.name {
                    thumbnailDungeon = selected.name
                    for view in thumbnails.arrangedSubviews { thumbnails.removeArrangedSubview(view); view.removeFromSuperview() }
                    for floor in visited where floor.name == selected.name {
                        let preview = MapView()
                        preview.atlas = true; preview.map = floor; preview.state = state
                        preview.widthAnchor.constraint(equalToConstant: 126).isActive = true
                        preview.heightAnchor.constraint(equalToConstant: 90).isActive = true
                        let selectFloor = {
                            guard let picker = pickerRef else { return }
                            requestedFloor = floor.id
                            NSApp.sendAction(picker.action!, to: picker.target, from: picker)
                        }
                        preview.onTile = { _, _ in selectFloor() }
                        let button = ActionButton("Level \(floor.floor)", selectFloor)
                        let item = stack([button, preview])
                        thumbnails.addArrangedSubview(item)
                    }
                }
                for case let item as NSStackView in thumbnails.arrangedSubviews {
                    guard let preview = item.arrangedSubviews.last as? MapView else { continue }
                    preview.wantsLayer = true
                    preview.layer?.borderWidth = preview.map?.id == selected.id ? 2 : 0
                    preview.layer?.borderColor = NSColor(hex: "#E5CC83").cgColor
                }
                atlas.needsDisplay = true
            }
            pickerRef = picker
            notes.body.addArrangedSubview(picker)
            notes.body.addArrangedSubview(mapRow)
            mapRow.widthAnchor.constraint(equalTo: notes.body.widthAnchor).isActive = true
            mapWidth = atlas.widthAnchor.constraint(equalTo: mapRow.widthAnchor)
            mapWidth?.isActive = true
            aspect = atlas.heightAnchor.constraint(equalTo: atlas.widthAnchor, multiplier: CGFloat(catalog.atlas.height) / CGFloat(catalog.atlas.width))
            aspect?.isActive = true
            notes.body.addArrangedSubview(text("Choose a visited dungeon, then select a floor thumbnail. Only explored areas appear. Gold and blue stairs lead up and down. Your current position is outlined. The atlas is a guide, not a teleport."))
            let explored = state.explored[catalog.atlas.id] ?? []
            for realm in catalog.realms {
                let locations = atlasLocations(realm, map: catalog.atlas, explored: explored)
                if !locations.isEmpty { notes.body.addArrangedSubview(text(locations.joined(separator: " / "))) }
            }
        case "journal":
            if state.won { notes.body.addArrangedSubview(text("The Heart is restored. Aetheria remembers your light.", size: 20)) }
            for entry in state.journal.reversed() {
                notes.body.addArrangedSubview(text("Day \(entry.day) / \(entry.title)", size: 19))
                notes.body.addArrangedSubview(text(entry.text))
            }
        case "bestiary":
            let encountered = catalog.creatures.filter { state.bestiary[$0.id] != nil }
            let progress = MeterBar(label: "Creatures encountered", height: 12)
            progress.update(value: encountered.count, maximum: catalog.creatures.count, color: experienceColor)
            let progressRow = meterRow(text("Creatures encountered", size: 17),
                                       text("\(encountered.count) / \(catalog.creatures.count)", size: 17), progress)
            notes.body.addArrangedSubview(progressRow)
            progressRow.widthAnchor.constraint(equalTo: notes.body.widthAnchor).isActive = true
            if encountered.isEmpty {
                notes.body.addArrangedSubview(text("Your bestiary is empty. Creatures appear here after you encounter them in battle."))
            }
            for creature in encountered {
                guard let entry = state.bestiary[creature.id] else { continue }
                notes.body.addArrangedSubview(text(creature.name, size: 20, color: NSColor(hex: creature.color)))
                notes.body.addArrangedSubview(text("Defeated: \(entry.defeated) / Lost to: \(entry.lost) / Escaped: \(entry.fled)"))
                notes.body.addArrangedSubview(text("\(creature.family) / Tier \(creature.tier) / \(creature.hp) HP / \(creature.attack) attack / \(creature.defense) defense"))
                notes.body.addArrangedSubview(text(creature.description))
                notes.body.addArrangedSubview(text("Weakness: \(creature.weakness) / Ability: \(creature.ability.isEmpty ? "None" : creature.ability)"))
            }
        case "path":
            notes.body.addArrangedSubview(text("Begin at 15. An elder's deeper lesson gives +25; the guardian's seal gives +20. At 60 virtue, meditate with the seal at its city's shrine. Eight awakened virtues open the First Light at [47, 30]. Shrine offerings cost 15 gold for +5 virtue; mastery at 100 is optional."))
            for realm in catalog.realms {
                guard let virtue = catalog.virtues.first(where: { $0.id == realm.virtue }) else { continue }
                let (row, _) = virtueRow(name: virtue.name, value: state.hero.virtues[virtue.id] ?? 0, color: NSColor(hex: virtue.color),
                                         awakened: state.flags.contains("attuned:\(realm.id)"), size: 20, barHeight: 12)
                notes.body.addArrangedSubview(row)
                row.widthAnchor.constraint(equalTo: notes.body.widthAnchor).isActive = true
                notes.body.addArrangedSubview(text(virtue.principle))
                let lesson = state.flags.contains("quest:\(realm.id)") ? "Learned" : "Awaiting"
                let seal = state.flags.contains("seal:\(realm.id)") ? "Recovered" : "Awaiting"
                let attuned = state.flags.contains("attuned:\(realm.id)") ? "Awakened" : "Awaiting"
                notes.body.addArrangedSubview(text("Elder in \(realm.city): \(lesson)\nSeal in \(realm.dungeon): \(seal)\nShrine in \(realm.city): \(attuned)"))
            }
        case "character":
            let h = state.hero
            notes.body.addArrangedSubview(text("Level \(h.level) / \(state.won ? "Lightkeeper" : "Wayfarer")", size: 22))
            notes.body.addArrangedSubview(text("Vitality  \(h.hp) / \(h.maxHp)\nAether  \(h.mana) / \(h.maxMana)\nExperience  \(h.xp) / \(h.level * 35)\n\n" + statistics.stringValue, size: 17))
            notes.body.addArrangedSubview(text("Weapon rank \(h.weapon)/3 / Armor rank \(h.armor)/3\nLeveling restores vitality and aether, adds 9 maximum health and 5 maximum aether, and improves attack and defense. City smiths upgrade weapons and armor."))
        default:
            for (heading, body) in [
                ("Walk the Reach", "WASD or arrows: move. In dungeons, W/S or up/down move forward/back; A/D or left/right turn. E: enter, speak, loot, stairs or shrine while on or next to it. Click a nearby tile or dungeon minimap to interact. R: camp for 3 rations. M: atlas. J: chronicle. C: spells. B: bestiary. V: virtues. 1/2: draught/vial. Escape closes field notes. F5 or Command+R reloads."),
                ("Face the dark", "Space/E: strike. G: guard and recover 3 aether. F: retreat. Every attack, spell or potion gives the enemy a turn. Matching elemental weaknesses deals 50% more damage. Fire suppresses regeneration; frost weakens two attacks. Aether spark never costs mana."),
                ("The Eightfold Path", "Visit every city elder, choose a lesson, and recover the seal on each dungeon's eighth depth. With a seal and at least 60 of its virtue, meditate at the city's shrine. All eight awakenings open the First Light at [47, 30]. Defeat the Unmaker, then interact with the Heart."),
                ("Stay a little longer", "Roads prevent random encounters. Camping above ground restores half your health and mana and cures poison. Inns restore you for 10 gold. Wells restore 8 aether daily. Defeat returns you to Hearthmere with seals, virtues and upgrades intact, costing at most 12 gold."),
                ("Your first steps", "Press E to enter Hearthmere. Walk north to Sister Elowen in the central square. Stock up, then visit the Hollow Root at [56, 44]. Its guardian is weak to fire."),
                ("Your journey", "Every action autosaves in ~/Library/Application Support/Aetheria/saves. Command+N: new; Command+O: import; Command+Shift+S: export. Windows and original web saves are compatible. Import and starting over preserve a .bak backup. Save failures pause gameplay; use Journey > Reload to retry.")
            ] {
                notes.body.addArrangedSubview(text(heading, size: 20))
                notes.body.addArrangedSubview(text(body))
            }
        }
        if smoke {
            let timer = Timer(timeInterval: 0.02, repeats: false) { _ in
                notes.contentView?.layoutSubtreeIfNeeded()
                if notes.body.frame.width < 200 || notes.body.frame.height <= 0 {
                    self.failSmoke("Field notes layout collapsed: \(name)")
                }
                if name == "bestiary" {
                    let rows = notes.body.arrangedSubviews
                    guard rows.count > 1, let row = rows[1] as? NSStackView,
                          let bar = row.arrangedSubviews.last as? MeterBar,
                          bar.value == state.bestiary.count, bar.maximum == catalog.creatures.count, bar.bounds.width > 100 else {
                        self.failSmoke("Bestiary progress bar missing or incorrect")
                    }
                    let labels = rows.compactMap { ($0 as? NSTextField)?.stringValue }
                    for creature in catalog.creatures {
                        guard labels.contains(creature.name) == (state.bestiary[creature.id] != nil) else {
                            self.failSmoke("Bestiary discovery list is incorrect")
                        }
                    }
                    if let rat = state.bestiary["rat"] {
                        guard labels.contains("Defeated: \(rat.defeated) / Lost to: \(rat.lost) / Escaped: \(rat.fled)") else {
                            self.failSmoke("Bestiary battle outcomes are missing")
                        }
                    }
                }
                if name == "atlas" {
                    let rows = notes.body.arrangedSubviews
                    guard let picker = rows.compactMap({ $0 as? AtlasPicker }).first,
                          let mapRow = rows.compactMap({ $0 as? NSStackView }).first,
                          let atlas = mapRow.arrangedSubviews.first as? MapView,
                          let sidebar = mapRow.arrangedSubviews.last as? NSScrollView,
                          let thumbnails = sidebar.documentView?.subviews.first as? NSStackView else {
                        self.failSmoke("Atlas floor selector or map is missing")
                    }
                    let visited = catalog.dungeons.filter { map in
                        (state.explored[map.id] ?? []).contains { $0 >= 0 && $0 < map.width * map.height }
                    }.sorted { $0.name == $1.name ? $0.floor < $1.floor : $0.name < $1.name }
                    var names: [String] = []
                    for floor in visited where !names.contains(floor.name) { names.append(floor.name) }
                    guard picker.numberOfItems == names.count + 1, atlas.map?.id == catalog.atlas.id else {
                        self.failSmoke("Atlas selector includes duplicate or unvisited dungeons")
                    }
                    for (index, dungeonName) in names.enumerated() {
                        guard picker.itemTitle(at: index + 1) == dungeonName else {
                            self.failSmoke("Atlas dungeon label is incorrect")
                        }
                        picker.selectItem(at: index + 1)
                        NSApp.sendAction(picker.action!, to: picker.target, from: picker)
                        let floorMaps = visited.filter { $0.name == dungeonName }
                        let initialFloor = floorMaps.first(where: { $0.id == state.mapId }) ?? floorMaps[0]
                        guard atlas.map?.id == initialFloor.id else { self.failSmoke("Atlas did not select the expected floor") }
                        let previews = thumbnails.arrangedSubviews.compactMap { ($0 as? NSStackView)?.arrangedSubviews.last as? MapView }
                        guard !sidebar.isHidden, previews.compactMap({ $0.map?.id }) == floorMaps.map({ $0.id }),
                              previews.first(where: { $0.map?.id == initialFloor.id })?.layer?.borderWidth == 2 else {
                            self.failSmoke("Dungeon thumbnails do not match the visited floors or selection")
                        }
                        for preview in previews {
                            guard let floorId = preview.map?.id else { self.failSmoke("Thumbnail has no dungeon floor") }
                            notes.contentView?.layoutSubtreeIfNeeded()
                            let point = preview.convert(NSPoint(x: preview.bounds.midX, y: preview.bounds.midY), to: nil)
                            guard let event = NSEvent.mouseEvent(with: .leftMouseDown, location: point, modifierFlags: [],
                                                                 timestamp: 0, windowNumber: notes.windowNumber, context: nil,
                                                                 eventNumber: 0, clickCount: 1, pressure: 1) else {
                                self.failSmoke("Cannot create thumbnail click")
                            }
                            preview.mouseDown(with: event)
                            guard atlas.map?.id == floorId, picker.indexOfSelectedItem == index + 1,
                                  preview.layer?.borderWidth == 2 else {
                                self.failSmoke("Clicking a thumbnail did not select its floor")
                            }
                            if state.mapId == floorId {
                                notes.contentView?.layoutSubtreeIfNeeded()
                                guard sidebar.frame.minX >= atlas.frame.maxX, sidebar.frame.width >= 145,
                                      previews.allSatisfy({ $0.bounds.width > 100 && $0.bounds.height > 70 }) else {
                                    self.failSmoke("Dungeon thumbnails are not laid out beside the atlas")
                                }
                                self.saveSmokeSnapshot(atlas, suffix: "-dungeon-atlas")
                                self.saveSmokeSnapshot(notes.contentView!, suffix: "-atlas-floors")
                            }
                        }
                    }
                    picker.selectItem(at: 0)
                    NSApp.sendAction(picker.action!, to: picker.target, from: picker)
                    guard atlas.map?.id == catalog.atlas.id, sidebar.isHidden else { self.failSmoke("Atlas did not return to the overworld") }
                }
                if ["help", "atlas", "path"].contains(name) || (name == "bestiary" && !state.bestiary.isEmpty) {
                    self.saveSmokeSnapshot(notes.contentView!, suffix: "-\(name)")
                }
                self.smokePanels.insert(name)
                notes.finish()
            }
            RunLoop.main.add(timer, forMode: .modalPanel)
        }
        let response = notes.present()
        if smoke && response != .stop { failSmoke("Field notes did not complete their modal session: \(name)") }
        if let spell = selectedSpell { act(GameAction(command: "cast", target: spell)) }
        window.makeFirstResponder(mapView)
    }

    @objc private func newJourney() {
        guard !busy, NSApp.modalWindow == nil else { return }
        let prompt = NSAlert()
        prompt.messageText = "Begin a new journey?"
        prompt.informativeText = "This replaces your current journey and retains it as a .bak backup."
        prompt.addButton(withTitle: "Cancel")
        prompt.addButton(withTitle: "Begin New Journey")
        let name = NSTextField(string: "The Wanderer")
        name.frame = NSRect(x: 0, y: 0, width: 300, height: 24)
        prompt.accessoryView = name
        if prompt.runModal() == .alertSecondButtonReturn { request(Request(operation: "new", name: name.stringValue)) }
    }

    @objc private func importJourney() {
        guard !busy, NSApp.modalWindow == nil else { return }
        let picker = NSOpenPanel()
        picker.title = "Import an Aetheria saved journey"
        picker.canChooseDirectories = false
        picker.allowsMultipleSelection = false
        picker.allowedContentTypes = [.json, .data]
        guard picker.runModal() == .OK, let url = picker.url else { return }
        let prompt = NSAlert()
        prompt.messageText = "Replace your current journey?"
        prompt.informativeText = "The selected save will be validated. Your current save is retained as a .bak backup."
        prompt.addButton(withTitle: "Cancel"); prompt.addButton(withTitle: "Import")
        if prompt.runModal() == .alertSecondButtonReturn { request(Request(operation: "import", path: url.path)) }
    }

    @objc private func exportJourney() {
        guard !busy, !blocked, state != nil, NSApp.modalWindow == nil else { return }
        let picker = NSSavePanel()
        picker.title = "Export your Aetheria journey"
        picker.nameFieldStringValue = "Aetheria-journey.json"
        picker.allowedContentTypes = [.json]
        if picker.runModal() == .OK, let url = picker.url { request(Request(operation: "export", path: url.path)) }
    }

    @objc private func reload() {
        guard NSApp.modalWindow == nil else { return }
        request(Request(operation: "load"))
    }
    @objc private func showSaves() { NSWorkspace.shared.open(saveDirectory) }
    @objc private func about() {
        NSApp.orderFrontStandardAboutPanel(options: [
            .applicationName: "Aetheria: The Eightfold Path",
            .applicationVersion: "1.1.0",
            .credits: NSAttributedString(string: "Native macOS AppKit interface with a shared .NET 10 game engine.\nEight cities. Twenty-four dungeon depths. Eight virtues. One shared dawn.")
        ])
    }
    @objc private func quit() { NSApp.terminate(nil) }

    private func alert(_ title: String, _ message: String) {
        let prompt = NSAlert()
        prompt.alertStyle = .warning; prompt.messageText = title; prompt.informativeText = message
        prompt.runModal()
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        if busy { NSSound.beep(); return false }
        NSApp.terminate(nil)
        return false
    }
    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        if busy { NSSound.beep(); return .terminateCancel }
        return .terminateNow
    }
    func applicationWillTerminate(_ notification: Notification) {
        engine?.stop()
        if lockDescriptor >= 0 { close(lockDescriptor) }
    }

    private func failSmoke(_ message: String) -> Never {
        FileHandle.standardError.write(Data("Mac smoke check failed: \(message)\n".utf8))
        engine?.stop()
        exit(1)
    }

    private func saveSmokeSnapshot(_ view: NSView, suffix: String = "") {
        guard let index = CommandLine.arguments.firstIndex(of: "--snapshot"),
              CommandLine.arguments.count > index + 1 else { return }
        let destination = URL(fileURLWithPath: CommandLine.arguments[index + 1])
        let url = suffix.isEmpty ? destination : URL(fileURLWithPath: destination.deletingPathExtension().path + suffix + ".png")
        do {
            guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
                failSmoke("Cannot create native snapshot")
            }
            view.effectiveAppearance.performAsCurrentDrawingAppearance {
                view.cacheDisplay(in: view.bounds, to: bitmap)
            }
            // Field windows draw on the window background, which cacheDisplay leaves transparent.
            guard let composite = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: bitmap.pixelsWide, pixelsHigh: bitmap.pixelsHigh,
                                                   bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                                                   colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0),
                  let context = NSGraphicsContext(bitmapImageRep: composite) else { failSmoke("Cannot compose native snapshot") }
            NSGraphicsContext.saveGraphicsState()
            NSGraphicsContext.current = context
            let rect = NSRect(x: 0, y: 0, width: bitmap.pixelsWide, height: bitmap.pixelsHigh)
            view.effectiveAppearance.performAsCurrentDrawingAppearance {
                (view.window?.backgroundColor ?? NSColor(hex: "#18271E")).setFill()
                rect.fill()
            }
            bitmap.draw(in: rect, from: .zero, operation: .sourceOver, fraction: 1, respectFlipped: false, hints: nil)
            NSGraphicsContext.restoreGraphicsState()
            guard let png = composite.representation(using: .png, properties: [:]) else { failSmoke("Cannot encode native snapshot") }
            try png.write(to: url)
        } catch { failSmoke(error.localizedDescription) }
    }

    private func checkAtlasVisibility(_ state: GameState, catalog: Catalog) {
        let atlas = MapView(frame: NSRect(x: 0, y: 0, width: 90, height: 30))
        atlas.atlas = true
        atlas.map = GameMap(id: "atlas-test", name: "Test", kind: "world", theme: "woodland",
                            tiles: [".t~"], entities: [Entity(id: "hidden", kind: "city", name: "Hidden", x: 1, y: 0)],
                            width: 3, height: 1, floor: 0)
        func colors(_ explored: [String: Set<Int>]) -> [NSColor] {
            atlas.state = GameState(hero: state.hero, mapId: "city-hearth", x: state.x, y: state.y,
                                    turn: state.turn, day: state.day, battle: nil, bestiary: state.bestiary,
                                    dialogue: nil, flags: state.flags, explored: explored, journal: state.journal,
                                    messages: state.messages, won: state.won)
            guard let image = atlas.bitmapImageRepForCachingDisplay(in: atlas.bounds) else {
                failSmoke("Cannot create atlas visibility image")
            }
            atlas.cacheDisplay(in: atlas.bounds, to: image)
            return [image.pixelsWide / 6, image.pixelsWide / 2, image.pixelsWide * 5 / 6].map { x in
                guard let color = image.colorAt(x: x, y: image.pixelsHigh / 2)?.usingColorSpace(.deviceRGB) else {
                    failSmoke("Cannot inspect atlas visibility image")
                }
                return color
            }
        }
        let empty = colors([:])
        let partial = colors(["atlas-test": [0]])
        let discovered = colors(["atlas-test": [0, 1]])
        guard empty[0] == empty[1], empty[1] == empty[2],
              partial[0] != empty[0], partial[1] == empty[1], partial[2] == empty[2],
              discovered[0] == partial[0], discovered[1] != partial[1], discovered[2] == partial[2] else {
            failSmoke("Atlas visibility: empty \(empty), partial \(partial), discovered \(discovered)")
        }
        let realm = catalog.realms[0]
        let city = realm.y * catalog.atlas.width + realm.x
        let dungeon = realm.dungeonY * catalog.atlas.width + realm.dungeonX
        guard atlasLocations(realm, map: catalog.atlas, explored: []).isEmpty,
              atlasLocations(realm, map: catalog.atlas, explored: [city]).first?.contains(realm.city) == true,
              atlasLocations(realm, map: catalog.atlas, explored: [city]).count == 1,
              atlasLocations(realm, map: catalog.atlas, explored: [dungeon]).first?.contains(realm.dungeon) == true,
              atlasLocations(realm, map: catalog.atlas, explored: [dungeon]).count == 1,
              atlasLocations(realm, map: catalog.atlas, explored: [city, dungeon]).count == 2 else {
            failSmoke("Atlas location details do not match explored areas")
        }
        let dungeonMap = GameMap(id: "dungeon-test", name: "Test", kind: "dungeon", theme: "woodland",
                                 tiles: ["#%_<"], entities: [Entity(id: "stair", kind: "stairsUp", name: "Up", x: 3, y: 0)],
                                 width: 4, height: 1, floor: 1)
        let dungeonAtlas = MapView(frame: NSRect(x: 0, y: 0, width: 160, height: 40))
        dungeonAtlas.atlas = true
        dungeonAtlas.map = dungeonMap
        func dungeonColors(_ explored: Set<Int>) -> [NSColor] {
            dungeonAtlas.state = GameState(hero: state.hero, mapId: "city-hearth", x: state.x, y: state.y,
                                           turn: state.turn, day: state.day, battle: nil, bestiary: state.bestiary,
                                           dialogue: nil, flags: state.flags, explored: [dungeonMap.id: explored],
                                           journal: state.journal, messages: state.messages, won: state.won)
            guard let image = dungeonAtlas.bitmapImageRepForCachingDisplay(in: dungeonAtlas.bounds) else {
                failSmoke("Cannot create dungeon atlas image")
            }
            dungeonAtlas.cacheDisplay(in: dungeonAtlas.bounds, to: image)
            return (0..<4).map { index in
                guard let color = image.colorAt(x: image.pixelsWide * (index * 2 + 1) / 8,
                                                y: image.pixelsHigh / 2)?.usingColorSpace(.deviceRGB) else {
                    failSmoke("Cannot inspect dungeon atlas image")
                }
                return color
            }
        }
        let unexplored = dungeonColors([])
        let visitedDungeon = dungeonColors([0, 1, 2])
        let stairsRevealed = dungeonColors([0, 1, 2, 3])
        guard visitedDungeon[0] == visitedDungeon[1], visitedDungeon[2] != visitedDungeon[0],
              visitedDungeon[3] == unexplored[3], stairsRevealed[3] != unexplored[3] else {
            failSmoke("Dungeon atlas revealed a secret wall or an unexplored area")
        }
    }

    private func checkWorldZoom(_ state: GameState) {
        let view = MapView(frame: NSRect(x: 0, y: 0, width: 460, height: 340))
        func check(kind: String, edge: CGFloat, y: CGFloat) {
            let map = GameMap(id: kind, name: "Test", kind: kind, theme: "woodland",
                              tiles: Array(repeating: String(repeating: ".", count: 60), count: 60),
                              entities: [], width: 60, height: 60, floor: 0)
            view.map = map
            view.state = GameState(hero: state.hero, mapId: map.id, x: 30, y: 30, turn: state.turn,
                                   day: state.day, battle: nil, bestiary: state.bestiary, dialogue: nil,
                                   flags: state.flags, explored: [map.id: Set(0..<3600)], journal: state.journal,
                                   messages: state.messages, won: state.won)
            guard let image = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
                failSmoke("Cannot create map zoom image")
            }
            view.cacheDisplay(in: view.bounds, to: image)
            var selected: (Int, Int)?
            view.onTile = { selected = ($0, $1) }
            for (x, expected) in [(edge - 1, 30), (edge + 1, 31)] {
                guard let event = NSEvent.mouseEvent(with: .leftMouseDown, location: NSPoint(x: x, y: y),
                                                     modifierFlags: [], timestamp: 0, windowNumber: 0,
                                                     context: nil, eventNumber: 0, clickCount: 1, pressure: 1) else {
                    failSmoke("Cannot create map selection event")
                }
                view.mouseDown(with: event)
                guard selected?.0 == expected, selected?.1 == 30 else {
                    failSmoke("\(kind) tile selection does not match the map zoom")
                }
            }
        }
        check(kind: "world", edge: 280, y: 180)
        check(kind: "city", edge: 240, y: 170)
    }

    private func advanceSmoke() {
        guard let state = state, let catalog = catalog else { failSmoke("Missing state or catalog") }
        switch smokeStep {
        case 0:
            guard catalog.creatures.count == 23, catalog.spells.count == 8,
                  catalog.realms.count == 8, state.mapId == "world" else { failSmoke("Incomplete game content") }
            checkAtlasVisibility(state, catalog: catalog)
            checkWorldZoom(state)
            guard let map = map, let cave = map.entities.first(where: { $0.kind == "dungeon" }) else {
                failSmoke("World map has no cave entrance")
            }
            var explored = state.explored
            explored[map.id] = Set(0..<(map.width * map.height))
            let cavePreview = GameState(hero: state.hero, mapId: map.id, x: cave.x - 1, y: cave.y,
                                        turn: state.turn, day: state.day, battle: state.battle,
                                        bestiary: state.bestiary, dialogue: state.dialogue, flags: state.flags,
                                        explored: explored, journal: state.journal, messages: state.messages, won: state.won)
            mapView.state = cavePreview
            mapView.needsDisplay = true
            saveSmokeSnapshot(mapView, suffix: "-cave")
            mapView.state = state
            mapView.needsDisplay = true
            smokeStep = 1
            act(GameAction(command: "interact"))
        case 1:
            guard state.mapId == "city-hearth" else { failSmoke("Native action did not enter Hearthmere") }
            smokeStep = 2
            act(GameAction(command: "move", dy: -1))
        case 2:
            guard state.y == 21 else { failSmoke("Native movement did not update") }
            smokeStep = 3
            act(GameAction(command: "cast", target: "mend"))
        case 3:
            guard state.hero.mana == 20 else { failSmoke("Native spell did not reach .NET engine") }
            smokeStep = 4
            request(Request(operation: "export", path: saveDirectory.appendingPathComponent("export.json").path))
        case 4:
            smokeStep = 5
            request(Request(operation: "new", name: "Mac Wayfarer"))
        case 5:
            guard state.hero.name == "Mac Wayfarer", state.mapId == "world" else { failSmoke("New journey failed") }
            smokeStep = 6
            request(Request(operation: "import", path: saveDirectory.appendingPathComponent("export.json").path))
        case 6:
            guard state.mapId == "city-hearth", state.y == 21, state.hero.mana == 20 else { failSmoke("Import did not restore exported journey") }
            window.contentView?.layoutSubtreeIfNeeded()
            guard virtueBars.count == 8, zip(virtueBars, catalog.virtues).allSatisfy({ $0.value == (state.hero.virtues[$1.id] ?? 0) && $0.bounds.width > 40 }) else {
                failSmoke("Virtue progress bars missing, wrong or collapsed: \(virtueBars.map { "\($0.virtueName)=\($0.value)@\(Int($0.bounds.width))" })")
            }
            for name in ["spells", "atlas", "journal", "bestiary", "path", "character", "help"] { panel(name) }
            guard smokePanels.count == 7 else { failSmoke("Not every field guide opened: \(smokePanels.sorted())") }
            let originalFrame = window.frame
            window.setContentSize(NSSize(width: 940, height: 640))
            window.contentView?.layoutSubtreeIfNeeded()
            guard mapView.bounds.height >= 240, mapView.bounds.width >= 200 else { failSmoke("Resized map layout collapsed") }
            window.setFrame(originalFrame, display: true)
            window.contentView?.layoutSubtreeIfNeeded()
            guard mapView.bounds.width >= 200, mapView.bounds.height >= 240 else { failSmoke("Map layout collapsed") }
            guard let log = logScroll.documentView, log.frame.height > 0 else { failSmoke("Chronicle layout collapsed") }
            let shownWidth = mapView.bounds.width
            toggleChronicle()
            window.contentView?.layoutSubtreeIfNeeded()
            guard chronicle.isHidden, chronicleMenuItem.state == .off,
                  chronicleButton.attributedTitle.string == "Show Chronicle", mapView.bounds.width > shownWidth + 100 else {
                failSmoke("Hiding the Chronicle did not free map space")
            }
            let h = state.hero
            guard !wanderer.isHidden, combat.isHidden, vitalityBar.value == h.hp, vitalityBar.maximum == h.maxHp,
                  aetherBar.value == h.mana, aetherBar.maximum == h.maxMana, experienceBar.value == h.xp,
                  experienceBar.maximum == h.level * 35,
                  [vitalityBar, aetherBar, experienceBar].allSatisfy({ $0.bounds.width > 100 }) else {
                failSmoke("Vitality, aether or experience bar missing or wrong")
            }
            if let view = window.contentView { saveSmokeSnapshot(view) }
            do {
                let exported = saveDirectory.appendingPathComponent("export.json")
                guard var journey = try JSONSerialization.jsonObject(with: Data(contentsOf: exported)) as? [String: Any] else {
                    failSmoke("Exported journey is not a JSON object")
                }
                journey["battle"] = ["creatureId": "rat", "entityId": "", "hp": 15, "maxHp": 15, "round": 0,
                                     "ward": 0, "chilled": 0, "boss": false] as [String: Any]
                let fixture = saveDirectory.appendingPathComponent("battle.json")
                try JSONSerialization.data(withJSONObject: journey).write(to: fixture)
                smokeStep = 7
                request(Request(operation: "import", path: fixture.path))
            } catch { failSmoke(error.localizedDescription) }
        case 7:
            window.contentView?.layoutSubtreeIfNeeded()
            guard state.battle != nil, wanderer.isHidden, !combat.isHidden, foeBar.value == 15, foeBar.maximum == 15,
                  foeBar.bounds.width > 100, combatHeroBar.value == state.hero.hp, combatAetherBar.value == state.hero.mana,
                  combatAetherBar.bounds.width > 100, battleLog.isEmpty else {
                failSmoke("Battle panel did not replace the Wanderer section")
            }
            smokeStep = 8
            act(GameAction(command: "guard"))
        case 8:
            window.contentView?.layoutSubtreeIfNeeded()
            guard state.battle != nil, !battleLog.isEmpty, battleLog.allSatisfy({ $0.latest }),
                  combatHeroBar.value == state.hero.hp, combatLog.arrangedSubviews.count == battleLog.count else {
                failSmoke("Blow-by-blow log did not record the guard round: \(battleLog.map { $0.message.text })")
            }
            guard chronicle.isHidden, messages.arrangedSubviews.compactMap({ ($0 as? NSTextField)?.stringValue })
                .contains(where: { $0.contains("recover 3 aether") }) else { failSmoke("Hidden Chronicle did not receive new messages") }
            toggleChronicle()
            window.contentView?.layoutSubtreeIfNeeded()
            guard !chronicle.isHidden, chronicleMenuItem.state == .on,
                  chronicleButton.attributedTitle.string == "Hide Chronicle" else { failSmoke("Chronicle did not reopen") }
            if let view = window.contentView { saveSmokeSnapshot(view, suffix: "-battle") }
            smokeStep = 9
            act(GameAction(command: "attack"))
        case 9...30 where state.battle != nil:
            guard battleLog.contains(where: { !$0.latest }) || battleLog.count == 8,
                  foeBar.value == state.battle?.hp else { failSmoke("Battle log or enemy bar did not advance") }
            smokeStep += 1
            act(GameAction(command: "attack"))
        case 9...30:
            guard !wanderer.isHidden, combat.isHidden, battleLog.isEmpty, state.hero.xp > 0,
                  experienceBar.value == state.hero.xp, state.bestiary["rat"]?.defeated == 1 else {
                failSmoke("Wanderer section, experience or bestiary did not update after battle")
            }
            panel("bestiary")
            do {
                let exported = saveDirectory.appendingPathComponent("export.json")
                guard var journey = try JSONSerialization.jsonObject(with: Data(contentsOf: exported)) as? [String: Any] else {
                    failSmoke("Exported journey is not a JSON object")
                }
                journey["mapId"] = "dungeon-hearth-1"
                journey["version"] = 1
                journey["x"] = 3
                journey["y"] = 4
                journey["explored"] = ["dungeon-hearth-1": Array(0..<(33 * 25))]
                let fixture = saveDirectory.appendingPathComponent("stairs.json")
                try JSONSerialization.data(withJSONObject: journey).write(to: fixture)
                smokeStep = 31
                request(Request(operation: "import", path: fixture.path))
            } catch { failSmoke(error.localizedDescription) }
        case 31:
            guard let map = map, map.id == "dungeon-hearth-1",
                  let up = map.entities.first(where: { $0.kind == "stairsUp" }),
                  let down = map.entities.first(where: { $0.kind == "stairsDown" }) else {
                failSmoke("Dungeon stairways are missing")
            }
            guard state.x == up.x, state.y == up.y,
                  directionButtons.map({ $0.attributedTitle.string }) == ["Forward", "Turn Left", "Back", "Turn Right"] else {
                failSmoke("Dungeon navigation did not activate")
            }
            panel("atlas")
            smokeDungeonOrigin = (state.x, state.y)
            smokeDungeonFacing = mapView.facing
            smokeDown = (down.x, down.y)
            let originalFrame = window.frame
            window.setContentSize(NSSize(width: 940, height: 640))
            window.contentView?.layoutSubtreeIfNeeded()
            guard let root = window.contentView, chronicleButton.convert(chronicleButton.bounds, to: root).maxX <= root.bounds.maxX else {
                failSmoke("Dungeon controls overflow the minimum window width")
            }
            window.setFrame(originalFrame, display: true)
            window.contentView?.layoutSubtreeIfNeeded()
            saveSmokeSnapshot(mapView, suffix: "-dungeon")
            let tiles = map.tiles.map(Array.init)
            var explored = state.explored
            explored[map.id] = Set(0..<(map.width * map.height))
            for (stair, suffix) in [(up, "-stairs-up"), (down, "-stairs-down")] {
                guard let direction = [DungeonDirection.north, .east, .south, .west].first(where: {
                    let v = $0.vector
                    let x = stair.x - v.x, y = stair.y - v.y
                    return x >= 0 && y >= 0 && x < map.width && y < map.height && tiles[y][x] == "_"
                }) else { failSmoke("Stair has no visible approach") }
                let v = direction.vector
                mapView.facing = direction
                mapView.state = GameState(hero: state.hero, mapId: map.id, x: stair.x - v.x, y: stair.y - v.y,
                                          turn: state.turn, day: state.day, battle: state.battle,
                                          bestiary: state.bestiary, dialogue: state.dialogue, flags: state.flags,
                                          explored: explored, journal: state.journal, messages: state.messages, won: state.won)
                mapView.needsDisplay = true
                saveSmokeSnapshot(mapView, suffix: suffix)
            }
            mapView.state = state
            mapView.facing = smokeDungeonFacing
            mapView.needsDisplay = true
            navigate("west")
            guard mapView.facing == smokeDungeonFacing.turned(-1) else { failSmoke("Dungeon turning failed") }
            navigate("east")
            guard mapView.facing == smokeDungeonFacing else { failSmoke("Dungeon turning did not return to the original direction") }
            smokeStep = 32
            navigate("north")
        case 32:
            let step = smokeDungeonFacing.vector
            guard state.x == smokeDungeonOrigin.x + step.x, state.y == smokeDungeonOrigin.y + step.y else {
                failSmoke("Forward movement did not follow facing")
            }
            smokeStep = 33
            navigate("south")
        case 33:
            guard state.x == smokeDungeonOrigin.x, state.y == smokeDungeonOrigin.y else { failSmoke("Backward movement did not reverse facing") }
            smokeStep = 34
            act(GameAction(command: "interact"))
        case 34:
            guard state.mapId == "world", directionButtons.map({ $0.attributedTitle.string }) == ["North", "West", "South", "East"] else {
                failSmoke("Dungeon exit did not restore overworld navigation")
            }
            do {
                let fixture = saveDirectory.appendingPathComponent("stairs.json")
                guard var journey = try JSONSerialization.jsonObject(with: Data(contentsOf: fixture)) as? [String: Any] else {
                    failSmoke("Dungeon fixture is not a JSON object")
                }
                journey["version"] = 2
                journey["x"] = smokeDown.x
                journey["y"] = smokeDown.y
                guard var explored = journey["explored"] as? [String: [Int]] else {
                    failSmoke("Dungeon fixture has no exploration data")
                }
                explored["dungeon-glass-1"] = [0]
                journey["explored"] = explored
                try JSONSerialization.data(withJSONObject: journey).write(to: fixture)
                smokeStep = 35
                request(Request(operation: "import", path: fixture.path))
            } catch { failSmoke(error.localizedDescription) }
        case 35:
            guard let down = map?.entities.first(where: { $0.kind == "stairsDown" }) else {
                failSmoke("Dungeon import did not restore stairs")
            }
            smokeStep = 36
            selectTile(down.x, down.y)
        case 36:
            guard state.mapId == "dungeon-hearth-2", let up = map?.entities.first(where: { $0.kind == "stairsUp" }),
                  state.x == up.x, state.y == up.y else {
                failSmoke("Descending did not restore the dungeon view")
            }
            panel("atlas")
            smokeStep = 37
            act(GameAction(command: "interact"))
        case 37:
            guard state.mapId == "dungeon-hearth-1", state.x == smokeDown.x, state.y == smokeDown.y else {
                failSmoke("Ascending did not restore the dungeon view")
            }
            do {
                let fixture = saveDirectory.appendingPathComponent("stairs.json")
                guard var journey = try JSONSerialization.jsonObject(with: Data(contentsOf: fixture)) as? [String: Any],
                      var hero = journey["hero"] as? [String: Any] else { failSmoke("Cannot create shop fixture") }
                journey["mapId"] = "city-hearth"
                journey["x"] = 6; journey["y"] = 8
                hero["gold"] = 25
                journey["hero"] = hero
                try JSONSerialization.data(withJSONObject: journey).write(to: fixture)
                smokeStep = 38
                request(Request(operation: "import", path: fixture.path))
            } catch { failSmoke(error.localizedDescription) }
        case 38:
            smokeStep = 39
            act(GameAction(command: "interact", target: "merchant-hearth"))
        case 39:
            var phase = 0
            var attempts = 0
            var shop: FieldWindow?
            let timer = Timer(timeInterval: 0.05, repeats: true) { timer in
                attempts += 1
                if attempts > 200 { self.failSmoke("Provisioner check timed out at phase \(phase), busy \(self.busy), modal \(String(describing: NSApp.modalWindow))") }
                guard let notes = NSApp.modalWindow as? FieldWindow else { return }
                if shop == nil { shop = notes }
                guard notes === shop else { self.failSmoke("Provisioner window reopened during a purchase") }
                if self.busy || notes.interactionLocked { return }
                let labels = notes.body.arrangedSubviews.compactMap { ($0 as? NSTextField)?.stringValue }
                guard let food = notes.body.arrangedSubviews.compactMap({ $0 as? ActionButton })
                    .first(where: { $0.title.hasPrefix("Trail rations") }) else { self.failSmoke("Provisioner choices missing") }
                switch phase {
                case 0:
                    guard labels.contains(where: { $0.contains("Gold: 25") }) else { self.failSmoke("Starting shop gold missing") }
                    phase = 1; food.performClick(nil)
                case 1:
                    guard self.state?.hero.gold == 13, labels.contains(where: { $0.contains("Gold: 13") }) else {
                        self.failSmoke("First purchase did not update the shop")
                    }
                    phase = 2; food.performClick(nil)
                case 2:
                    guard self.state?.hero.gold == 1, labels.contains(where: { $0.contains("Gold: 1") }) else {
                        self.failSmoke("Repeated purchase did not update the shop")
                    }
                    phase = 3; food.performClick(nil)
                default:
                    guard self.state?.hero.gold == 1,
                          labels.contains(where: { $0.contains("You do not have enough gold.") }) else {
                        self.failSmoke("Unaffordable purchase did not leave the shop open with feedback")
                    }
                    timer.invalidate()
                    notes.finish()
                }
            }
            RunLoop.main.add(timer, forMode: .modalPanel)
            smokeStep = 40
            resolveDialogue()
        case 40:
            guard state.dialogue == nil, state.hero.gold == 1 else { failSmoke("Closing the provisioner failed") }
            smokeStep = 41
            request(Request(operation: "load"))
        case 41:
            guard state.dialogue == nil, state.hero.gold == 1 else { failSmoke("Provisioner changes did not survive reload") }
            engine?.stop()
            do {
                if let directory = smokeDirectory { try FileManager.default.removeItem(at: directory) }
            } catch { failSmoke(error.localizedDescription) }
            print("Native Mac smoke check passed: window, maps, first-person dungeon navigation, spell, save, meters and battle panel.")
            NSApp.terminate(nil)
        default: failSmoke("Unknown smoke step")
        }
    }
}
