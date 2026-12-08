import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile


def download_prerelease(tag, destination):
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+-PR[0-9]+-[0-9]+", tag):
        raise ValueError(f"Expected a PR version, got {tag!r}")

    release = json.loads(subprocess.check_output([
        "gh", "release", "view", tag, "--json", "tagName,isDraft,isPrerelease,assets",
    ]))
    if release["tagName"] != tag or release["isDraft"] or not release["isPrerelease"]:
        raise ValueError(f"{tag} must be a published GitHub prerelease")

    commit = subprocess.check_output(
        ["git", "rev-parse", "--verify", f"refs/tags/{tag}^{{commit}}"], text=True,
    ).strip()
    subprocess.run(["git", "merge-base", "--is-ancestor", commit, "HEAD"], check=True)
    manifest = subprocess.check_output(
        ["git", "show", f"{commit}:.github/prerelease-projects.txt"], text=True,
    )
    package_ids = [Path(project).name for project in manifest.splitlines() if project.strip()]
    if not package_ids:
        raise ValueError(f"No prerelease projects at {commit}")

    assets = {asset["name"]: asset for asset in release["assets"]}
    destination.mkdir(parents=True, exist_ok=True)
    for package_id in package_ids:
        filenames = [f"{package_id}.{tag}.{extension}" for extension in ("nupkg", "snupkg")]
        subprocess.run(["gh", "release", "download", tag, "--dir", str(destination),
                        "--pattern", filenames[0], "--pattern", filenames[1]], check=True)
        for name in filenames:
            archive = destination / name
            digest = "sha256:" + hashlib.sha256(archive.read_bytes()).hexdigest()
            if assets[name]["digest"] != digest:
                raise ValueError(f"Release digest mismatch for {name}")
            with ZipFile(archive) as package:
                metadata = ET.fromstring(package.read(f"{package_id}.nuspec")).find("{*}metadata")
            if (metadata.findtext("{*}id") != package_id or metadata.findtext("{*}version") != tag
                    or metadata.find("{*}repository").get("commit") != commit):
                raise ValueError(f"Unexpected package identity, version or source commit in {name}")
        print(f"Verified {package_id} {tag} at {commit}", flush=True)


if __name__ == "__main__":
    download_prerelease(sys.argv[1], Path(sys.argv[2]))
