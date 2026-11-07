from __future__ import annotations

import argparse
import re
import struct
import zlib
from dataclasses import dataclass
from pathlib import Path


FREESECT = 0xFFFFFFFF
ENDOFCHAIN = 0xFFFFFFFE
FATSECT = 0xFFFFFFFD
DIFSECT = 0xFFFFFFFC
MAXREGSECT = 0xFFFFFFFA


@dataclass
class DirEntry:
    name: str
    type: int
    child: int
    start: int
    size: int


class CompoundFile:
    def __init__(self, data: bytes):
        self.data = data
        if data[:8] != b"\xd0\xcf\x11\xe0\xa1\xb1\x1a\xe1":
            raise ValueError("not an OLE compound document")

        self.sector_size = 1 << struct.unpack_from("<H", data, 30)[0]
        self.mini_sector_size = 1 << struct.unpack_from("<H", data, 32)[0]
        self.num_fat = struct.unpack_from("<I", data, 44)[0]
        self.first_dir = struct.unpack_from("<I", data, 48)[0]
        self.mini_cutoff = struct.unpack_from("<I", data, 56)[0]
        self.first_minifat = struct.unpack_from("<I", data, 60)[0]
        self.num_minifat = struct.unpack_from("<I", data, 64)[0]
        first_difat = struct.unpack_from("<I", data, 68)[0]
        num_difat = struct.unpack_from("<I", data, 72)[0]

        difat = list(struct.unpack_from("<109I", data, 76))
        sid = first_difat
        for _ in range(num_difat):
            sector = self._sector(sid)
            entries = struct.unpack_from(f"<{self.sector_size // 4}I", sector, 0)
            difat.extend(entries[:-1])
            sid = entries[-1]
            if sid in (FREESECT, ENDOFCHAIN):
                break

        fat_sectors = [x for x in difat if x < MAXREGSECT][: self.num_fat]
        fat_bytes = b"".join(self._sector(sid) for sid in fat_sectors)
        self.fat = list(struct.unpack(f"<{len(fat_bytes) // 4}I", fat_bytes))

        self.dir_entries = self._read_directory()
        self.root = self.dir_entries[0]
        self.minifat = self._read_minifat()
        self.mini_stream = self._read_regular_stream(self.root.start, self.root.size)
        self.paths = {}
        self._walk(0, [])

    def _sector(self, sid: int) -> bytes:
        off = (sid + 1) * self.sector_size
        return self.data[off : off + self.sector_size]

    def _chain(self, start: int) -> list[int]:
        chain = []
        sid = start
        seen = set()
        while sid not in (FREESECT, ENDOFCHAIN) and sid < len(self.fat) and sid not in seen:
            seen.add(sid)
            chain.append(sid)
            sid = self.fat[sid]
        return chain

    def _read_regular_stream(self, start: int, size: int) -> bytes:
        if start in (FREESECT, ENDOFCHAIN):
            return b""
        out = b"".join(self._sector(sid) for sid in self._chain(start))
        return out[:size]

    def _read_minifat(self) -> list[int]:
        if self.num_minifat == 0 or self.first_minifat in (FREESECT, ENDOFCHAIN):
            return []
        raw = b"".join(self._sector(sid) for sid in self._chain(self.first_minifat))
        return list(struct.unpack(f"<{len(raw) // 4}I", raw))

    def _read_mini_stream(self, start: int, size: int) -> bytes:
        out = bytearray()
        sid = start
        seen = set()
        while sid not in (FREESECT, ENDOFCHAIN) and sid < len(self.minifat) and sid not in seen:
            seen.add(sid)
            off = sid * self.mini_sector_size
            out.extend(self.mini_stream[off : off + self.mini_sector_size])
            sid = self.minifat[sid]
        return bytes(out[:size])

    def _read_directory(self) -> list[DirEntry]:
        raw = b"".join(self._sector(sid) for sid in self._chain(self.first_dir))
        entries = []
        for off in range(0, len(raw), 128):
            entry = raw[off : off + 128]
            if len(entry) < 128:
                continue
            name_len = struct.unpack_from("<H", entry, 64)[0]
            name = entry[: max(0, name_len - 2)].decode("utf-16le", errors="ignore")
            entry_type = entry[66]
            child = struct.unpack_from("<I", entry, 76)[0]
            start = struct.unpack_from("<I", entry, 116)[0]
            size = struct.unpack_from("<Q", entry, 120)[0]
            entries.append(DirEntry(name, entry_type, child, start, size))
        return entries

    def _walk_siblings(self, idx: int, parent: list[str]) -> None:
        if idx in (FREESECT, ENDOFCHAIN) or idx >= len(self.dir_entries):
            return
        left = struct.unpack_from("<I", self._dir_raw(idx), 68)[0]
        right = struct.unpack_from("<I", self._dir_raw(idx), 72)[0]
        self._walk_siblings(left, parent)
        self._walk(idx, parent)
        self._walk_siblings(right, parent)

    def _dir_raw(self, idx: int) -> bytes:
        raw = b"".join(self._sector(sid) for sid in self._chain(self.first_dir))
        return raw[idx * 128 : idx * 128 + 128]

    def _walk(self, idx: int, parent: list[str]) -> None:
        if idx >= len(self.dir_entries):
            return
        entry = self.dir_entries[idx]
        if idx != 0 and entry.name:
            path = "/".join(parent + [entry.name])
            self.paths[path] = idx
            next_parent = parent + [entry.name] if entry.type in (1, 5) else parent
        else:
            next_parent = parent
        if entry.child not in (FREESECT, ENDOFCHAIN):
            self._walk_siblings(entry.child, next_parent)

    def read_stream(self, path: str) -> bytes:
        entry = self.dir_entries[self.paths[path]]
        if entry.size < self.mini_cutoff and entry.type == 2:
            return self._read_mini_stream(entry.start, entry.size)
        return self._read_regular_stream(entry.start, entry.size)


def hwp_record_text(section: bytes) -> str:
    parts = []
    pos = 0
    while pos + 4 <= len(section):
        header = struct.unpack_from("<I", section, pos)[0]
        pos += 4
        tag_id = header & 0x3FF
        size = (header >> 20) & 0xFFF
        if size == 0xFFF:
            if pos + 4 > len(section):
                break
            size = struct.unpack_from("<I", section, pos)[0]
            pos += 4
        payload = section[pos : pos + size]
        pos += size
        if tag_id == 67:
            text = payload.decode("utf-16le", errors="ignore")
            text = re.sub(r"[\x00-\x08\x0b-\x1f]", "", text)
            text = text.replace("\r", "\n")
            if text.strip():
                parts.append(text.strip())
    if parts:
        return "\n".join(parts)

    decoded = section.decode("utf-16le", errors="ignore")
    runs = re.findall(r"[가-힣A-Za-z0-9][가-힣A-Za-z0-9\s.,:;()\[\]/%+-]{3,}", decoded)
    return "\n".join(run.strip() for run in runs if run.strip())


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    cf = CompoundFile(args.input.read_bytes())
    header = cf.read_stream("FileHeader")
    flags = struct.unpack_from("<I", header, 36)[0] if len(header) >= 40 else 0
    compressed = bool(flags & 1)

    sections = sorted(path for path in cf.paths if path.startswith("BodyText/Section"))
    texts = []
    for path in sections:
        data = cf.read_stream(path)
        if compressed:
            data = zlib.decompress(data, -15)
        texts.append(f"\n\n===== {path} =====\n\n{hwp_record_text(data)}")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text("\n".join(texts).strip() + "\n", encoding="utf-8")
    print(f"wrote {args.output} ({len(sections)} sections, compressed={compressed})")


if __name__ == "__main__":
    main()
