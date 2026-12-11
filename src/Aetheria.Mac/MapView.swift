import AppKit

enum DungeonDirection: Int {
    case north, east, south, west

    var vector: (x: Int, y: Int) {
        switch self {
        case .north: return (0, -1)
        case .east: return (1, 0)
        case .south: return (0, 1)
        case .west: return (-1, 0)
        }
    }
    var name: String { ["North", "East", "South", "West"][rawValue] }
    func turned(_ steps: Int) -> DungeonDirection {
        DungeonDirection(rawValue: (rawValue + steps + 4) % 4)!
    }
}

extension NSColor {
    convenience init(hex: String) {
        let value = UInt32(hex.trimmingCharacters(in: CharacterSet(charactersIn: "#")), radix: 16) ?? 0
        self.init(srgbRed: CGFloat((value >> 16) & 255) / 255,
                  green: CGFloat((value >> 8) & 255) / 255,
                  blue: CGFloat(value & 255) / 255, alpha: 1)
    }
}

final class MapView: NSView {
    var state: GameState?
    var map: GameMap?
    var atlas = false
    var facing: DungeonDirection = .south
    var onTile: ((Int, Int) -> Void)?
    var onKey: ((NSEvent) -> Bool)?
    private var originX = 0, originY = 0
    private var tileWidth: CGFloat = 32, tileHeight: CGFloat = 32
    override var isFlipped: Bool { true }
    override var acceptsFirstResponder: Bool { true }

    override func keyDown(with event: NSEvent) {
        if onKey?(event) != true { super.keyDown(with: event) }
    }

    override func mouseDown(with event: NSEvent) {
        window?.makeFirstResponder(self)
        let point = convert(event.locationInWindow, from: nil)
        if !atlas, map?.kind == "dungeon", let state = state {
            let size: CGFloat = 14
            let mini = NSRect(x: bounds.maxX - size * 9 - 12, y: 12, width: size * 9, height: size * 9)
            if mini.contains(point) {
                onTile?(state.x + Int((point.x - mini.minX) / size) - 4,
                        state.y + Int((point.y - mini.minY) / size) - 4)
            }
            return
        }
        onTile?(Int(point.x / tileWidth) + originX, Int(point.y / tileHeight) + originY)
    }

    private func fill(_ rect: NSRect, _ color: String) {
        NSColor(hex: color).setFill()
        rect.fill()
    }

    private func polygon(_ points: [NSPoint], _ color: String) {
        guard let first = points.first else { return }
        let path = NSBezierPath()
        path.move(to: first)
        for point in points.dropFirst() { path.line(to: point) }
        path.close()
        NSColor(hex: color).setFill()
        path.fill()
    }

    override func draw(_ dirtyRect: NSRect) {
        NSBezierPath(rect: bounds).addClip()
        fill(bounds, "#101C15")
        guard let map = map, let state = state, bounds.width > 0, bounds.height > 0 else { return }
        NSGraphicsContext.current?.imageInterpolation = .none
        NSGraphicsContext.current?.shouldAntialias = false
        let tiles = map.tiles.map { $0.map { $0 == "%" ? "#" : $0 } }
        if !atlas && map.kind == "dungeon" {
            drawDungeon(map, state, tiles)
            return
        }
        let cols: Int, rows: Int
        if atlas {
            tileWidth = bounds.width / CGFloat(map.width)
            tileHeight = bounds.height / CGFloat(map.height)
            cols = map.width; rows = map.height; originX = 0; originY = 0
        } else {
            tileWidth = max(20, min(36, min(bounds.width / 23, bounds.height / 17)))
            if map.kind == "world" { tileWidth *= 2 }
            tileHeight = tileWidth
            cols = Int(ceil(bounds.width / tileWidth))
            rows = Int(ceil(bounds.height / tileHeight))
            originX = map.width < cols ? -(cols - map.width) / 2 : min(max(0, state.x - cols / 2), map.width - cols)
            originY = map.height < rows ? -(rows - map.height) / 2 : min(max(0, state.y - rows / 2), map.height - rows)
        }
        let explored = state.explored[map.id] ?? []
        let dungeon = map.kind == "dungeon" || map.kind == "sanctum"
        for row in 0..<rows {
            for col in 0..<cols {
                let x = col + originX, y = row + originY
                guard x >= 0, y >= 0, x < map.width, y < map.height else { continue }
                if atlas && !explored.contains(y * map.width + x) { continue }
                let rect = NSRect(x: CGFloat(col) * tileWidth, y: CGFloat(row) * tileHeight, width: tileWidth, height: tileHeight)
                tile(tiles[y][x], x: x, y: y, rect: rect, dungeon: dungeon)
                if !atlas {
                    if !explored.contains(y * map.width + x) {
                        NSColor(hex: "#101C18").withAlphaComponent(0.94).setFill()
                        rect.fill()
                    } else if dungeon && pow(Double(x - state.x), 2) + pow(Double(y - state.y), 2) > 36 {
                        NSColor.black.withAlphaComponent(0.65).setFill()
                        rect.fill()
                    } else if map.kind == "world" && pow(Double(x - state.x), 2) + pow(Double(y - state.y), 2) > 20.25 {
                        NSColor(hex: "#172A18").withAlphaComponent(0.27).setFill()
                        rect.fill()
                    }
                }
            }
        }
        for entity in map.entities {
            if state.flags.contains("removed:\(entity.id)") { continue }
            guard explored.contains(entity.y * map.width + entity.x) else { continue }
            if atlas {
                let kinds = map.kind == "dungeon" ? ["stairsUp", "stairsDown"] : ["city", "dungeon", "sanctum"]
                guard kinds.contains(entity.kind) else { continue }
            } else {
                if dungeon && pow(Double(entity.x - state.x), 2) + pow(Double(entity.y - state.y), 2) > 36 { continue }
            }
            let rect = NSRect(x: CGFloat(entity.x - originX) * tileWidth, y: CGFloat(entity.y - originY) * tileHeight,
                              width: tileWidth, height: tileHeight)
            if !bounds.intersects(rect) { continue }
            drawEntity(entity, rect: rect)
        }
        if !atlas || state.mapId == map.id {
            let rect = NSRect(x: CGFloat(state.x - originX) * tileWidth, y: CGFloat(state.y - originY) * tileHeight,
                              width: tileWidth, height: tileHeight)
            NSColor(hex: "#E5CC83").setStroke()
            NSBezierPath(rect: rect.insetBy(dx: 1, dy: 1)).stroke()
            if !atlas { hero(rect) }
        }
    }

    private func drawDungeon(_ map: GameMap, _ state: GameState, _ tiles: [[Character]]) {
        let w = bounds.width, h = bounds.height
        let forward = facing.vector
        let fx = Double(forward.x), fy = Double(forward.y)
        let px = -fy * 0.66, py = fx * 0.66
        let cx = Double(state.x) + 0.5, cy = Double(state.y) + 0.5
        let columns = max(1, Int(w / 3))
        let columnWidth = w / CGFloat(columns)
        let maxDepth = 6.0
        let explored = state.explored[map.id] ?? []
        func wall(_ x: Int, _ y: Int) -> Bool {
            x < 0 || y < 0 || x >= map.width || y >= map.height || "#H~^".contains(tiles[y][x])
        }
        func shade(_ base: NSColor, _ amount: CGFloat) -> NSColor {
            base.blended(withFraction: min(max(amount, 0), 0.9), of: NSColor(hex: "#101814")) ?? base
        }
        for i in 0..<32 {
            let fraction = CGFloat(i) / 32
            shade(NSColor(hex: "#394139"), fraction * 0.6).setFill()
            NSRect(x: 0, y: h * fraction / 2, width: w, height: h / 64 + 1).fill()
            shade(NSColor(hex: "#5C5947"), (1 - fraction) * 0.6).setFill()
            NSRect(x: 0, y: h / 2 + h * fraction / 2, width: w, height: h / 64 + 1).fill()
        }
        let floorLines = NSBezierPath()
        floorLines.lineWidth = 1
        for depth in 1...6 {
            let y = h / 2 + h / (2 * CGFloat(depth))
            floorLines.move(to: NSPoint(x: 0, y: y))
            floorLines.line(to: NSPoint(x: w, y: y))
        }
        for x in -4...4 {
            floorLines.move(to: NSPoint(x: w / 2, y: h / 2))
            floorLines.line(to: NSPoint(x: w / 2 + CGFloat(x) * w / 4, y: h))
        }
        NSColor(hex: "#686956").withAlphaComponent(0.35).setStroke()
        floorLines.stroke()
        var depths = [Double](repeating: maxDepth, count: columns)
        for column in 0..<columns {
            let camera = 2 * (Double(column) + 0.5) / Double(columns) - 1
            let rx = fx + px * camera, ry = fy + py * camera
            var x = state.x, y = state.y
            let deltaX = rx == 0 ? Double.infinity : abs(1 / rx)
            let deltaY = ry == 0 ? Double.infinity : abs(1 / ry)
            let stepX = rx < 0 ? -1 : 1, stepY = ry < 0 ? -1 : 1
            var sideX = (rx < 0 ? cx - Double(x) : Double(x + 1) - cx) * deltaX
            var sideY = (ry < 0 ? cy - Double(y) : Double(y + 1) - cy) * deltaY
            var distance = 0.0, vertical = false
            while distance < maxDepth {
                if sideX < sideY {
                    distance = sideX; sideX += deltaX; x += stepX; vertical = true
                } else {
                    distance = sideY; sideY += deltaY; y += stepY; vertical = false
                }
                if wall(x, y) { break }
            }
            guard distance < maxDepth else { continue }
            depths[column] = distance
            let wallHeight = min(h * 4, h / CGFloat(max(distance, 0.1)))
            let top = (h - wallHeight) / 2
            let hit = vertical ? cy + distance * ry : cx + distance * rx
            let mortarX = (hit - floor(hit)) * 4
            let mortar = mortarX - floor(mortarX) < 0.055
            let base = NSColor(hex: mortar ? "#454B3D" : vertical ? "#79806A" : "#6C7562")
            for row in 0..<8 {
                let wallY = top + CGFloat(row) * wallHeight / 8
                let color = row % 2 == 0 ? base : shade(base, 0.09)
                shade(color, CGFloat(distance / maxDepth) * 0.65).setFill()
                NSRect(x: CGFloat(column) * columnWidth, y: wallY, width: columnWidth + 1, height: wallHeight / 8 + 1).fill()
                shade(NSColor(hex: "#303A31"), CGFloat(distance / maxDepth) * 0.5).setFill()
                NSRect(x: CGFloat(column) * columnWidth, y: wallY, width: columnWidth + 1, height: max(1, wallHeight / 100)).fill()
            }
        }
        let visible = map.entities.filter {
            !state.flags.contains("removed:\($0.id)") && explored.contains($0.y * map.width + $0.x)
                && ($0.x - state.x) * ($0.x - state.x) + ($0.y - state.y) * ($0.y - state.y) <= 36
        }.compactMap { entity -> (Entity, Double, Double)? in
            let dx = Double(entity.x) - Double(state.x), dy = Double(entity.y) - Double(state.y)
            let depth = dx * fx + dy * fy
            let lateral = dx * px / 0.66 + dy * py / 0.66
            return depth > 0.1 && depth < maxDepth ? (entity, depth, lateral) : nil
        }.sorted { $0.1 > $1.1 }
        for (entity, depth, lateral) in visible {
            let size = min(h * 0.4, h * 0.4 / CGFloat(depth))
            let x = w / 2 + CGFloat(lateral / (depth * 0.66)) * w / 2 - size / 2
            let rect = NSRect(x: x, y: h / 2 - size * 0.18, width: size, height: size)
            guard rect.intersects(bounds), let context = NSGraphicsContext.current?.cgContext else { continue }
            context.saveGState()
            let path = CGMutablePath()
            for column in 0..<columns where depths[column] > depth {
                path.addRect(CGRect(x: CGFloat(column) * columnWidth, y: 0, width: columnWidth + 1, height: h))
            }
            context.addPath(path)
            context.clip()
            drawDungeonEntity(entity, rect: rect)
            context.restoreGState()
        }
        drawDungeonMinimap(map, state, tiles, explored: explored)
    }

    private func drawDungeonEntity(_ entity: Entity, rect: NSRect) {
        if entity.kind == "stairsUp" || entity.kind == "stairsDown" {
            drawEntity(entity, rect: rect)
            return
        }
        let body = rect.insetBy(dx: rect.width * 0.2, dy: rect.height * 0.2)
        switch entity.kind {
        case "chest":
            fill(body, "#A47845")
            fill(NSRect(x: body.minX, y: body.midY, width: body.width, height: body.height * 0.12), "#4A3829")
            fill(NSRect(x: body.midX - body.width * 0.08, y: body.midY, width: body.width * 0.16, height: body.height * 0.25), "#E5CC83")
        case "monster", "boss":
            fill(body, entity.kind == "boss" ? "#B8A0DD" : "#B8836B")
            for x in [body.minX + body.width * 0.2, body.minX + body.width * 0.65] {
                fill(NSRect(x: x, y: body.minY + body.height * 0.3, width: body.width * 0.15, height: body.height * 0.12), "#F2D48A")
            }
        default: break
        }
    }

    private func drawDungeonMinimap(_ map: GameMap, _ state: GameState, _ tiles: [[Character]], explored: Set<Int>) {
        let size: CGFloat = 14
        let mini = NSRect(x: bounds.maxX - size * 9 - 12, y: 12, width: size * 9, height: size * 9)
        fill(mini.insetBy(dx: -3, dy: -3), "#141E18")
        for row in 0..<9 {
            for col in 0..<9 {
                let x = state.x + col - 4, y = state.y + row - 4
                guard x >= 0, y >= 0, x < map.width, y < map.height,
                      explored.contains(y * map.width + x) else { continue }
                let cell = NSRect(x: mini.minX + CGFloat(col) * size, y: mini.minY + CGFloat(row) * size, width: size - 1, height: size - 1)
                fill(cell, tiles[y][x] == "#" ? "#465348" : "#858570")
                if let entity = map.entities.first(where: { $0.x == x && $0.y == y && !state.flags.contains("removed:\($0.id)") }),
                   (x - state.x) * (x - state.x) + (y - state.y) * (y - state.y) <= 36 {
                    let color = entity.kind == "stairsUp" ? "#E5CC83" : entity.kind == "stairsDown" ? "#91C6BC" : "#D6A28D"
                    fill(cell.insetBy(dx: 4, dy: 4), color)
                }
            }
        }
        let center = NSPoint(x: mini.midX, y: mini.midY)
        let direction = facing.vector
        let dx = CGFloat(direction.x), dy = CGFloat(direction.y)
        polygon([NSPoint(x: center.x + dx * 6, y: center.y + dy * 6),
                 NSPoint(x: center.x - dx * 4 - dy * 4, y: center.y - dy * 4 + dx * 4),
                 NSPoint(x: center.x - dx * 4 + dy * 4, y: center.y - dy * 4 - dx * 4)], "#F1D58C")
    }

    private func tile(_ tile: Character, x: Int, y: Int, rect: NSRect, dungeon: Bool) {
        let colors: [Character: String] = [
            "~": "#2C4B48", "^": "#344337", "#": "#303D34", "H": "#7C7659",
            "_": "#515344", ":": "#A09C70", ";": "#6E7863", "*": "#97A797",
            "=": "#999366", "+": "#938867", "<": "#515344", ">": "#515344"
        ]
        let grass = (x * 7 + y * 13) % 3 == 0 ? "#465A36" : "#50623C"
        fill(rect, colors[tile] ?? (dungeon ? "#515344" : grass))
        if atlas { return }
        func r(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ c: String) {
            fill(NSRect(x: rect.minX + x * rect.width / 32, y: rect.minY + y * rect.height / 32,
                        width: w * rect.width / 32, height: h * rect.height / 32), c)
        }
        switch tile {
        case "t":
            r(14, 19, 4, 12, "#514D33")
            polygon([NSPoint(x: rect.midX, y: rect.minY + 1), NSPoint(x: rect.minX + 2, y: rect.maxY - 5),
                     NSPoint(x: rect.maxX - 2, y: rect.maxY - 5)], "#2C492E")
            r(12, 12, 7, 9, "#6A814C")
        case "^":
            polygon([NSPoint(x: rect.midX, y: rect.minY + 1), NSPoint(x: rect.minX, y: rect.maxY),
                     NSPoint(x: rect.maxX, y: rect.maxY)], "#6A765E")
            r(13, 5, 6, 4, "#B2B6A0")
        case "~":
            r(3, 8, 11, 1, "#49675A"); r(17, 20, 10, 1, "#49675A")
        case "#", "H", "_", "=", "+", "<", ">":
            for y in stride(from: 2, to: 32, by: 8) { r(0, CGFloat(y), 32, 1, "#404739") }
            r(15, 2, 1, 8, "#404739"); r(7, 10, 1, 8, "#404739")
        case "f", ",":
            r(6, 12, 3, 3, "#D0BD83"); r(24, 22, 3, 3, "#DCA0B3")
        default:
            r(CGFloat((x * 3 + y) % 25), 7, 2, 1, "#71804A")
            r(19, CGFloat((x + y * 3) % 25), 2, 1, "#71804A")
        }
    }

    private func drawEntity(_ entity: Entity, rect: NSRect) {
        if atlas && map?.kind != "dungeon" {
            let marker = NSRect(x: rect.midX - 3, y: rect.midY - 3, width: 6, height: 6)
            fill(marker, entity.kind == "city" ? "#E5CC83" : "#DCA0B3")
            return
        }
        let inset = rect.insetBy(dx: rect.width * 0.18, dy: rect.height * 0.18)
        switch entity.kind {
        case "city":
            fill(inset, "#B7B08C")
            fill(NSRect(x: rect.midX - 3, y: rect.midY + 1, width: 6, height: rect.height / 3), "#25372B")
            fill(NSRect(x: inset.minX, y: inset.minY - 3, width: 6, height: 8), "#D0B978")
        case "dungeon":
            func point(_ x: CGFloat, _ y: CGFloat) -> NSPoint {
                NSPoint(x: rect.minX + x * rect.width / 32, y: rect.minY + y * rect.height / 32)
            }
            polygon([point(1, 28), point(3, 18), point(8, 8), point(13, 5), point(20, 6),
                     point(25, 10), point(30, 20), point(31, 28)], "#687360")
            polygon([point(3, 20), point(9, 9), point(14, 7), point(20, 8), point(16, 11),
                     point(10, 12), point(7, 19)], "#A1AA91")
            polygon([point(6, 28), point(7, 21), point(10, 16), point(14, 13), point(19, 13),
                     point(23, 16), point(26, 22), point(27, 28)], "#26332B")
            polygon([point(9, 28), point(10, 21), point(13, 17), point(19, 17),
                     point(22, 21), point(23, 28)], "#101B17")
            polygon([point(5, 28), point(11, 27), point(22, 27), point(28, 29),
                     point(26, 31), point(7, 31)], "#8A9075")
        case "sanctum":
            NSColor(hex: "#B8A0DD").setFill()
            NSBezierPath(ovalIn: inset).fill()
            fill(inset.insetBy(dx: 5, dy: 5), "#101C15")
        case "stairsUp", "stairsDown":
            func point(_ x: CGFloat, _ y: CGFloat) -> NSPoint {
                NSPoint(x: rect.minX + x * rect.width / 32, y: rect.minY + y * rect.height / 32)
            }
            func block(_ x: CGFloat, _ y: CGFloat, _ width: CGFloat, _ height: CGFloat, _ color: String) {
                fill(NSRect(x: rect.minX + x * rect.width / 32, y: rect.minY + y * rect.height / 32,
                            width: width * rect.width / 32, height: height * rect.height / 32), color)
            }
            let up = entity.kind == "stairsUp"
            block(1, 2, 30, 28, "#26332B")
            for step in 0..<5 {
                let shade = up ? step : 4 - step
                let colors = ["#D2C9A6", "#B6AF8F", "#99977E", "#7C816E", "#606A5D"]
                block(3, CGFloat(4 + step * 5), 15, 4, colors[shade])
            }
            let arrow = up
                ? [point(24, 4), point(30, 12), point(27, 12), point(27, 25), point(21, 25), point(21, 12), point(18, 12)]
                : [point(21, 5), point(27, 5), point(27, 18), point(30, 18), point(24, 27), point(18, 18), point(21, 18)]
            polygon(arrow, up ? "#E5CC83" : "#91C6BC")
        case "monster", "boss":
            fill(inset, entity.kind == "boss" ? "#B8A0DD" : "#B8836B")
            fill(NSRect(x: inset.minX + 3, y: inset.minY + 5, width: 3, height: 3), "#F2D48A")
            fill(NSRect(x: inset.maxX - 6, y: inset.minY + 5, width: 3, height: 3), "#F2D48A")
        case "shrine", "heart":
            fill(inset, "#D4C289"); fill(inset.insetBy(dx: 5, dy: 5), "#91C6BC")
        case "chest":
            fill(inset, "#9E7848")
            fill(NSRect(x: rect.midX - 2, y: inset.minY, width: 4, height: inset.height), "#E5CC83")
        default:
            if entity.kind.lowercased().contains("stairs") || entity.kind.lowercased().contains("exit") {
                fill(inset, "#C5C9B0")
                fill(inset.insetBy(dx: 4, dy: 4), "#303D34")
            } else {
                fill(NSRect(x: rect.midX - 4, y: inset.minY, width: 8, height: 8), "#D0B38B")
                fill(NSRect(x: rect.midX - 7, y: inset.minY + 9, width: 14, height: 13), "#B8A0DD")
            }
        }
    }

    private func hero(_ rect: NSRect) {
        let unit = rect.width / 32
        func r(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ c: String) {
            fill(NSRect(x: rect.minX + x * unit, y: rect.minY + y * unit, width: w * unit, height: h * unit), c)
        }
        r(9, 14, 16, 15, "#5C8990"); r(12, 7, 9, 8, "#D0B38B")
        r(10, 4, 14, 6, "#ABC0A4"); r(13, 9, 9, 2, "#2B4240")
        r(11, 20, 13, 2, "#E5CC83"); r(27, 12, 2, 15, "#C0C6B3")
        r(10, 28, 5, 3, "#453F32"); r(20, 28, 5, 3, "#453F32")
    }
}
