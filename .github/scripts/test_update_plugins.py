import unittest
from unittest import mock

import update_plugins as updates

REPO = "Renomaly/Plugin"
OLD, NEW = "a" * 40, "b" * 40
CHANGE = {"title": "Wave", "link": "Renomaly/Caretaker#1", "plugins": "", "qa": "1. He waves."}


class Plugin:
    """Stands in for GitHub with one plugin. Keeps what was changed."""

    def __init__(self, pinned=OLD, pulls=(), closed=(), moved=()):
        self.pinned, self.pulls, self.closed, self.moved = {"tip": pinned}, list(pulls), list(closed), moved
        self.branches, self.changed = set(), []

    def call(self, token, path, method="GET", body=None, optional=False):
        path = path.removeprefix(f"repos/{REPO}")
        if method != "GET":
            self.changed.append((method, path, body))
            return {"sha": "made", "number": 9}
        if path == "":
            return {"default_branch": "main", "full_name": REPO}
        if path == "/git/ref/heads/main":
            return {"object": {"sha": "tip"}}
        if path.startswith("/git/ref/heads/"):
            return {} if path.rsplit("/", 1)[1] in self.branches else None
        if path.startswith("/contents/"):
            sha = self.pinned.get(path.split("ref=")[1])
            return {"type": "submodule", "sha": sha} if sha else None
        if path.startswith("/pulls?state=open"):
            return self.pulls
        if path.startswith("/pulls?state=closed"):
            return self.closed
        if "/files" in path:
            number = int(path.split("/")[2])
            return [{"filename": updates.FOLDER}] if number in self.moved and path.endswith("&page=1") else []
        if path.startswith("/git/commits/"):
            return {"tree": {"sha": "tree"}}
        raise AssertionError(path)

    def made(self, method, path):
        return [body for how, where, body in self.changed if (how, where) == (method, path)]


def pull(number, branch, title="Something", body="", head="head"):
    return {"number": number, "title": title, "body": body, "head": {"ref": branch, "sha": head, "repo": {"full_name": REPO}}}


class Updating(unittest.TestCase):
    def update(self, plugin, found=(CHANGE,), interface=()):
        with mock.patch.multiple(
            updates, call=plugin.call, changes=lambda *_: list(found), all_interfaces=lambda _: {},
            interface_changes=lambda *_: list(interface), is_before=lambda old, new: old <= new,
            git=lambda *_: "src/Something.cs",
        ):
            return updates.update(REPO, NEW, "token", "own")

    def test_opens_a_pull_request_that_only_moves_him(self):
        plugin = Plugin()
        self.assertEqual("got a pull request", self.update(plugin))
        tree, = plugin.made("POST", "/git/trees")
        self.assertEqual({"base_tree": "tree", "tree": [{"path": "shared/Caretaker", "mode": "160000", "type": "commit", "sha": NEW}]}, tree)
        commit, = plugin.made("POST", "/git/commits")
        self.assertEqual((["tip"], "Renomaly", "Renomaly"), (commit["parents"], commit["author"]["name"], commit["committer"]["name"]))
        opened, = plugin.made("POST", "/pulls")
        self.assertEqual(("Move to Caretaker bbbbbbb", "caretaker-update-bbbbbbb", "main"), (opened["title"], opened["head"], opened["base"]))
        self.assertIn("## QA notes", opened["body"])
        self.assertIn("He waves.", opened["body"])

    def test_says_when_a_plugin_has_more_to_do(self):
        for more in ({"found": [{**CHANGE, "plugins": "**For plugins that use him:** keep `X`."}]}, {"interface": ["+ int X { get; }"]}):
            plugin = Plugin()
            self.update(plugin, **more)
            opened, = plugin.made("POST", "/pulls")
            self.assertTrue(opened["title"].endswith("(may need changes here)"))
            self.assertIn("X", opened["body"].split("## What's new")[0])

    def test_leaves_these_alone(self):
        cases = {
            "has no Caretaker on its main branch yet": Plugin(pinned=None),
            "is up to date": Plugin(pinned=NEW),
            "waits, because another open pull request moves him": Plugin(pulls=[pull(3, "by-hand")], moved=[3]),
            "had a pull request for this version that was closed": Plugin(closed=[pull(4, "caretaker-update-bbbbbbb")]),
        }
        for answer, plugin in cases.items():
            self.assertEqual(answer, self.update(plugin))
            self.assertEqual([], plugin.changed)

    def test_an_open_pull_request_by_hand_about_something_else_is_no_reason_to_wait(self):
        self.assertEqual("got a pull request", self.update(Plugin(pulls=[pull(3, "by-hand")])))

    def test_adds_a_commit_to_its_open_pull_request_and_keeps_what_was_written(self):
        body = f"Mine before\n{updates.START}old{updates.END}\nMine after"
        plugin = Plugin(pulls=[pull(5, "caretaker-update-aaaaaaa", "Move to Caretaker aaaaaaa (may need changes here)", body)])
        plugin.pinned["head"] = "ab"
        self.assertEqual("got another commit in its open pull request", self.update(plugin))
        commit, = plugin.made("POST", "/git/commits")
        self.assertEqual(["head"], commit["parents"])
        moved, = plugin.made("PATCH", "/git/refs/heads/caretaker-update-aaaaaaa")
        self.assertFalse(moved["force"])
        changed, = plugin.made("PATCH", "/pulls/5")
        self.assertEqual("Move to Caretaker bbbbbbb (may need changes here)", changed["title"])
        self.assertTrue(changed["body"].startswith("Mine before\n") and changed["body"].endswith("\nMine after"))
        self.assertNotIn("old", changed["body"].split("opened by itself")[0])

    def test_changes_nothing_when_its_pull_request_has_the_newest(self):
        plugin = Plugin(pulls=[pull(5, "caretaker-update-bbbbbbb")])
        plugin.pinned["head"] = NEW
        self.assertEqual("has an open pull request for it already", self.update(plugin))
        self.assertEqual([], plugin.changed)


class Reading(unittest.TestCase):
    BODY = (
        "What it does.\n\n**For plugins that use him:**\n- Keep `X`.\n\nAnd save it.\n\n**Something else:** no.\n\n"
        "## QA notes\n\n**What to test in game:** 1. This.\n\n---\n_Generated by a tool_"
    )

    def test_finds_the_parts_for_plugins_and_qa(self):
        self.assertEqual("**For plugins that use him:**\n- Keep `X`.\n\nAnd save it.", updates.for_plugins(self.BODY))
        self.assertEqual("**What to test in game:** 1. This.", updates.qa_notes(self.BODY))
        self.assertEqual(("", ""), (updates.for_plugins("Nothing."), updates.qa_notes("Nothing.")))

    def test_numbers_and_names_link_to_nothing_in_the_plugin(self):
        self.assertEqual("See #<!-- -->24, @<!-- -->name and a#b", updates.plain("See #24, @name and a#b"))

    def test_passes_on_only_the_owners_words(self):
        for association, qa in (("OWNER", "1. This."), ("CONTRIBUTOR", ""), ("NONE", "")):
            answer = {"body": "## QA notes\r\n1. This.", "author_association": association}
            with mock.patch.multiple(updates, git=lambda *_: "c" * 40 + "\tWave (#7)\n", call=lambda *_, **__: answer):
                change, = updates.changes(OLD, NEW, "own")
            self.assertEqual(("Wave", "Renomaly/Caretaker#7", qa), (change["title"], change["link"], change["qa"]))

    def test_sees_what_an_interface_asks_for_but_not_its_comments(self):
        old = updates.interfaces("public interface IHost : IOther\n{\n    /// <summary>Old.</summary>\n    int A { get; }\n}\n")
        new = updates.interfaces("public interface IHost : IOther\n{\n    /// <summary>New.</summary>\n    int A { get; }\n\n    int B { get; }\n}\n")
        self.assertEqual(["  IHost", "+ int B { get; }"], updates.interface_changes(old, new))
        self.assertEqual([], updates.interface_changes(old, old))


if __name__ == "__main__":
    unittest.main()
