import Foundation

struct GameAction: Encodable {
    let command: String
    var dx = 0
    var dy = 0
    var target = ""
    var choice = ""
}

struct Request: Encodable {
    let operation: String
    var action: GameAction?
    var name: String?
    var path: String?
}

struct Response: Decodable {
    let ok: Bool
    let error: String?
    let state: GameState?
    let map: GameMap?
    let objective: String?
    let catalog: Catalog?
}

struct GameState: Decodable {
    let hero: Hero
    let mapId: String
    let x, y, turn, day: Int
    let battle: Battle?
    let bestiary: [String: BestiaryEntry]
    let dialogue: Dialogue?
    let flags: Set<String>
    let explored: [String: Set<Int>]
    let journal: [JournalEntry]
    let messages: [Message]
    let won: Bool
}

struct BestiaryEntry: Decodable {
    let defeated, lost, fled: Int
}

struct Hero: Decodable {
    let name: String
    let level, xp, hp, maxHp, mana, maxMana, gold, food, potions, ether, weapon, armor, attack, defense: Int
    let poisoned: Bool
    let virtues: [String: Int]
}

struct Battle: Decodable {
    let creatureId: String
    let hp, maxHp, ward, chilled: Int
    let boss: Bool
}

struct Dialogue: Decodable {
    let title, speaker, text: String
    let choices: [Choice]
}
struct Choice: Decodable { let id, text: String }
struct Message: Decodable, Equatable { let text, tone: String }
struct JournalEntry: Decodable { let title, text: String; let day: Int }
struct Entity: Decodable { let id, kind, name: String; let x, y: Int }

struct GameMap: Decodable {
    let id, name, kind, theme: String
    let tiles: [String]
    let entities: [Entity]
    let width, height, floor: Int
}

struct Catalog: Decodable {
    let virtues: [Virtue]
    let realms: [Realm]
    let creatures: [Creature]
    let spells: [Spell]
    let atlas: GameMap
    let dungeons: [GameMap]
}
struct Virtue: Decodable { let id, name, color, principle: String }
struct Realm: Decodable {
    let id, city, dungeon, virtue, elder: String
    let x, y, dungeonX, dungeonY: Int
}
struct Creature: Decodable {
    let id, name, family, weakness, ability, description, color: String
    let tier, hp, attack, defense: Int
}
struct Spell: Decodable {
    let id, name, element, description: String
    let cost, level: Int
}

enum EngineError: LocalizedError {
    case unavailable(String)
    var errorDescription: String? {
        switch self { case .unavailable(let message): return message }
    }
}

// Only the serial engine queue accesses these pipes and the response buffer.
final class Engine {
    private let process = Process()
    private let input = Pipe()
    private let output = Pipe()
    private var buffer = Data()
    private var closed = false

    init(saveDirectory: URL) throws {
        guard let resources = Bundle.main.resourceURL else {
            throw EngineError.unavailable("The application resources are missing. Rebuild or reinstall Aetheria.")
        }
        process.executableURL = resources.appendingPathComponent("Engine/Aetheria.Engine")
        process.arguments = [saveDirectory.path]
        process.standardInput = input
        process.standardOutput = output
        process.standardError = FileHandle.standardError
        try process.run()
    }

    func send(_ request: Request) throws -> Response {
        guard !closed, process.isRunning else {
            throw EngineError.unavailable("The game engine stopped. Quit and reopen Aetheria; your last saved journey is preserved.")
        }
        var data = try JSONEncoder().encode(request)
        data.append(10)
        try input.fileHandleForWriting.write(contentsOf: data)
        while !buffer.contains(10) {
            let chunk = output.fileHandleForReading.availableData
            guard !chunk.isEmpty else {
                throw EngineError.unavailable("The game engine closed its connection. Quit and reopen Aetheria.")
            }
            buffer.append(chunk)
        }
        let end = buffer.firstIndex(of: 10)!
        let line = Data(buffer[..<end])
        buffer.removeSubrange(...end)
        let response = try JSONDecoder().decode(Response.self, from: line)
        guard response.ok else {
            throw EngineError.unavailable(response.error ?? "The game engine rejected the request.")
        }
        guard response.state != nil, response.map != nil, response.objective != nil else {
            throw EngineError.unavailable("The engine returned an incomplete journey.")
        }
        return response
    }

    func stop() {
        guard !closed else { return }
        closed = true
        input.fileHandleForWriting.closeFile()
        if process.isRunning { process.waitUntilExit() }
        output.fileHandleForReading.closeFile()
    }
}
