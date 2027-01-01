"""Apply verified offline, reward and opening-pacing deltas to a NEW Snowlift 1.3.0 project."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil


def digest(text):
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


def replacements(project, manifest):
    result = {}
    for key, entry in manifest["files"].items():
        relative = Path(key)
        if relative.is_absolute() or ".." in relative.parts:
            raise ValueError(f"Invalid project path: {key}")
        file = project / relative
        original = file.read_text(encoding="utf-8-sig")
        if digest(original) != entry["before"]:
            raise ValueError(f"Unexpected source revision: {key}")
        lines = original.splitlines(keepends=True)
        for edit in reversed(entry["edits"]):
            at, before = edit["at"], edit["before"]
            if lines[at:at+len(before)] != before:
                raise ValueError(f"Unexpected source context: {key}:{at+1}")
            lines[at:at+len(before)] = edit["after"]
        changed = "".join(lines)
        if digest(changed) != entry["after"]:
            raise ValueError(f"Unexpected output: {key}")
        result[relative] = changed
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path, nargs="?")
    parser.add_argument("--verify-only", action="store_true")
    parser.add_argument("--platform", choices=("Windows", "Android"), required=True)
    args = parser.parse_args()
    source = args.source.resolve()
    for folder in ("Assets", "Packages", "ProjectSettings"):
        if not (source / folder).is_dir():
            parser.error(f"Missing project directory: {folder}")
    data = json.loads(Path(__file__).with_name("correction.json").read_text(encoding="utf-8"))
    content = replacements(source, data[args.platform])
    if args.verify_only:
        print(f"Verified {len(content)} exact source deltas; no files written.")
        return
    if args.destination is None:
        parser.error("A new destination is required")
    destination = args.destination.resolve()
    if destination.exists() or destination == source or source in destination.parents:
        parser.error("Destination must be new and outside source")
    destination.mkdir(parents=True)
    for folder in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(source / folder, destination / folder)
    if (source / ".gitignore").is_file():
        shutil.copy2(source / ".gitignore", destination / ".gitignore")
    for relative, changed in content.items():
        (destination / relative).write_text(changed, encoding="utf-8", newline="\n")
    print(f"Applied {len(content)} verified deltas to new copy: {destination}")


if __name__ == "__main__":
    main()
