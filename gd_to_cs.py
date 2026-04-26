#!/usr/bin/env python3
"""
gd_to_cs.py – Convert GDScript files to C# skeletons.
"""

import os
import re
import sys
from pathlib import Path

PROJECT_ROOT = Path(r"D:\dev\github\godot_heightmap_plugin")

# ----------------------------------------------------------------------
# Helper functions
# ----------------------------------------------------------------------
def is_ignored(path: Path) -> bool:
    """Ignore 'native' and 'shaders' directories."""
    parts = path.parts
    return "native" in parts or "shaders" in parts

def to_cs_name(name: str) -> str:
    """Convert a GDScript class name to a valid C# class name."""
    return re.sub(r"[^0-9a-zA-Z_]", "_", name)

def extract_class_name(content: str) -> str:
    """Pull out the first `class_name` line, or deduce from file name."""
    m = re.search(r"class_name\s+(\w+)", content)
    if m:
        return m.group(1)
    # Fallback: file name without extension
    return Path(content).stem

def extract_exports(content: str):
    """Return a list of exported properties as tuples (type, name, default)."""
    exports = []
    for line in content.splitlines():
        line = line.strip()
        if line.startswith("@export"):
            # @export var foo : int = 0
            m = re.match(r"@export\s+var\s+(\w+)\s*:\s*(\w+)(?:\s*=\s*(.*))?", line)
            if m:
                name, typ, default = m.groups()
                exports.append((typ, name, default.strip() if default else None))
    return exports

def extract_signals(content: str):
    """Return list of signal names and optional args."""
    signals = []
    for line in content.splitlines():
        line = line.strip()
        if line.startswith("signal"):
            # signal foo(bar, baz)
            m = re.match(r"signal\s+(\w+)(?:\(([^)]*)\))?", line)
            if m:
                name, args = m.groups()
                if args:
                    args = [arg.strip() for arg in args.split(",")]
                else:
                    args = []
                signals.append((name, args))
    return signals

def extract_functions(content: str):
    """Return a list of function signatures as strings."""
    funcs = []
    for line in content.splitlines():
        line = line.strip()
        if line.startswith("func"):
            # func foo(bar: int, baz: String) -> void
            m = re.match(r"func\s+(\w+)\s*\(([^)]*)\)(?:\s*->\s*(\w+))?", line)
            if m:
                name, params, ret = m.groups()
                funcs.append((name, params, ret))
    return funcs

# ----------------------------------------------------------------------
# Core conversion routine
# ----------------------------------------------------------------------
def convert_gd_to_cs(gd_path: Path):
    with gd_path.open("r", encoding="utf-8") as f:
        gd_content = f.read()

    class_name = extract_class_name(gd_content) or gd_path.stem
    cs_class_name = to_cs_name(class_name)
    cs_file_path = gd_path.with_suffix(".cs")

    # Header
    cs_lines = [
        f"using Godot;",
        f"using System;",
        "",
        f"public partial class {cs_class_name} : Node3D",
        "{",
    ]

    # Exports
    exports = extract_exports(gd_content)
    for typ, name, default in exports:
        cs_lines.append(f"    [Export] public {typ} {name} {{ get; set; }}{(' = ' + default) if default else ''};")

    # Signals
    signals = extract_signals(gd_content)
    for name, args in signals:
        args_def = ", ".join(f"public delegate void {name}Handler({', '.join(['object ' + a for a in args])})" if args else "")
        cs_lines.append(f"    [Signal] public delegate void {name}();")

    # Functions
    funcs = extract_functions(gd_content)
    for name, params, ret in funcs:
        cs_lines.append(f"    public void {name}({params})")
        cs_lines.append("    {")
        cs_lines.append("        /* TODO: Translate logic from GDScript to C# */")
        cs_lines.append("    }")

    # Close class
    cs_lines.append("}")

    # Write file
    with cs_file_path.open("w", encoding="utf-8") as f:
        f.write("\n".join(cs_lines))

    print(f"Created {cs_file_path}")

# ----------------------------------------------------------------------
# Main entry point
# ----------------------------------------------------------------------
def main():
    gd_files = []
    for root, dirs, files in os.walk(PROJECT_ROOT):
        # Skip ignored directories
        dirs[:] = [d for d in dirs if not is_ignored(Path(root) / d)]
        for file in files:
            if file.endswith(".gd"):
                gd_files.append(Path(root) / file)

    print(f"Found {len(gd_files)} GDScript files to convert.")
    for gd_path in gd_files:
        convert_gd_to_cs(gd_path)

    print("Conversion finished. Please review the generated .cs files before deleting the .gd files.")

if __name__ == "__main__":
    main()
