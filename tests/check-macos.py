"""Check the packaged Mac engine protocol without touching the player's journey."""
import json
import pathlib
import subprocess
import sys
import tempfile
import unittest


APP = pathlib.Path(sys.argv.pop(1) if len(sys.argv) > 1 else
                   "artifacts/osx-arm64/Aetheria.app").resolve()
ENGINE = APP / "Contents/Resources/Engine/Aetheria.Engine"


class MacEngineChecks(unittest.TestCase):
    def run_requests(self, directory, requests):
        lines = [r if isinstance(r, str) else json.dumps(r) for r in requests]
        result = subprocess.run(
            [str(ENGINE), str(directory)], input="\n".join(lines) + "\n",
            capture_output=True, text=True, timeout=30, check=True)
        responses = [json.loads(line) for line in result.stdout.splitlines()]
        self.assertEqual(len(responses), len(requests), result.stderr)
        return responses

    def test_native_commands_and_portable_save_round_trip(self):
        with tempfile.TemporaryDirectory(prefix="Aetheria-protocol-") as directory:
            path = pathlib.Path(directory)
            export = str(path / "journey.json")
            replies = self.run_requests(path, [
                {"operation": "load"},
                {"operation": "action", "action": {"command": "interact"}},
                {"operation": "action", "action": {"command": "move", "dy": -1}},
                {"operation": "action", "action": {"command": "cast", "target": "mend"}},
                {"operation": "export", "path": export},
                {"operation": "new", "name": "Mac Wayfarer"},
                {"operation": "import", "path": export},
                {"operation": "load"},
            ])
            self.assertTrue(all(r["ok"] for r in replies), replies)
            catalog = replies[0]["catalog"]
            self.assertEqual((len(catalog["realms"]), len(catalog["creatures"]),
                              len(catalog["spells"])), (8, 23, 8))
            self.assertEqual(len(catalog["dungeons"]), 64)
            self.assertEqual({m["floor"] for m in catalog["dungeons"]}, set(range(1, 9)))
            self.assertEqual(len({m["id"] for m in catalog["dungeons"]}), 64)
            self.assertEqual(replies[1]["map"]["id"], "city-hearth")
            self.assertEqual(replies[2]["state"]["y"], 21)
            self.assertEqual(replies[3]["state"]["hero"]["mana"], 20)
            self.assertEqual(replies[5]["state"]["hero"]["name"], "Mac Wayfarer")
            self.assertEqual(replies[6]["state"], replies[3]["state"])
            self.assertEqual(replies[7]["state"], replies[6]["state"])
            self.assertTrue((path / "ae7e8100000040008000000000000001.json.bak").exists())

    def test_errors_are_explicit_and_never_replace_a_journey(self):
        with tempfile.TemporaryDirectory(prefix="Aetheria-errors-") as directory:
            path = pathlib.Path(directory)
            original = self.run_requests(path, [{"operation": "load"}])[0]["state"]
            save = path / "ae7e8100000040008000000000000001.json"
            saved_bytes = save.read_bytes()
            invalid = path / "invalid.json"
            invalid.write_text('{"version":999}', encoding="utf-8")
            replies = self.run_requests(path, [
                '{"operation":',
                {"operation": "not-an-operation"},
                {"operation": "action", "action": {"command": "not-an-action"}},
                {"operation": "import", "path": str(invalid)},
                {"operation": "import", "path": str(path / "missing.json")},
                {"operation": "export", "path": "relative.json"},
                {"operation": "export", "path": str(path)},
            ])
            for response in replies:
                self.assertFalse(response["ok"])
                self.assertTrue(response["error"])
            self.assertEqual(save.read_bytes(), saved_bytes)
            loaded = self.run_requests(path, [{"operation": "load"}])[0]
            self.assertEqual(loaded["state"], original)

    def test_imported_battle_and_dialogue_use_shared_game_rules(self):
        with tempfile.TemporaryDirectory(prefix="Aetheria-combat-") as directory:
            path = pathlib.Path(directory)
            state = self.run_requests(path, [{"operation": "load"}])[0]["state"]
            state["battle"] = {"creatureId": "rat", "entityId": "", "hp": 15,
                               "maxHp": 15, "round": 0, "ward": 0, "chilled": 0, "boss": False}
            fixture = path / "battle.json"
            fixture.write_text(json.dumps(state), encoding="utf-8")
            replies = self.run_requests(path, [
                {"operation": "import", "path": str(fixture)},
                {"operation": "action", "action": {"command": "guard"}},
                {"operation": "action", "action": {"command": "cast", "target": "ember"}},
                {"operation": "action", "action": {"command": "attack"}},
            ])
            self.assertTrue(all(r["ok"] for r in replies), replies)
            self.assertIsNone(replies[-1]["state"]["battle"])
            self.assertGreater(replies[-1]["state"]["hero"]["xp"], 0)
            state["battle"] = None
            state["dialogue"] = {"title": "The path", "speaker": "Elder",
                                 "text": "Choose your lesson.",
                                 "choices": [{"id": "quest:hearth:good", "text": "Choose mercy."}]}
            fixture.write_text(json.dumps(state), encoding="utf-8")
            replies = self.run_requests(path, [
                {"operation": "import", "path": str(fixture)},
                {"operation": "action", "action": {"command": "choose", "choice": "quest:hearth:good"}},
                {"operation": "action", "action": {"command": "close"}},
            ])
            self.assertTrue(all(r["ok"] for r in replies), replies)
            self.assertEqual(replies[-1]["state"]["hero"]["virtues"]["mercy"], 40)
            self.assertIn("quest:hearth", replies[-1]["state"]["flags"])
            self.assertIsNone(replies[-1]["state"]["dialogue"])

    def test_recovery_after_a_corrupt_startup_save_includes_ui_content(self):
        with tempfile.TemporaryDirectory(prefix="Aetheria-recovery-") as directory:
            path = pathlib.Path(directory)
            save = path / "ae7e8100000040008000000000000001.json"
            save.write_text("corrupt original", encoding="utf-8")
            replies = self.run_requests(path, [
                {"operation": "load"},
                {"operation": "new", "name": "Recovered"},
            ])
            self.assertFalse(replies[0]["ok"])
            self.assertTrue(replies[1]["ok"])
            self.assertEqual(len(replies[1]["catalog"]["realms"]), 8)
            self.assertEqual(replies[1]["state"]["hero"]["name"], "Recovered")
            self.assertEqual(save.with_suffix(".json.bak").read_text(), "corrupt original")


if __name__ == "__main__":
    unittest.main()
