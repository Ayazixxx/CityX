# READS A SAVED UNITY MESH (.asset, text) INTO NUMPY, so a Blender script works on the game's own body: its points, paint coordinates, triangles
# and bone weights, not an export that may be old. Only the layout our builders write: floats, up to four bones a point.
import re

import numpy as np

# The order Unity keeps a vertex's channels in.
POSITION, NORMAL, TANGENT, COLOUR, UV0, UV1 = 0, 1, 2, 3, 4, 5
WEIGHTS, BONES = 12, 13


def read(path):
    """{"co", "no", "uv", "tri", "weights", "bones", "bind"}: in Unity's axes (x right, y up, z forward)."""
    text = open(path, "r", encoding="utf-8", errors="ignore").read()
    count = int(re.search(r"m_VertexCount: (\d+)", text).group(1))
    block = text[text.index("m_Channels:"):text.index("m_DataSize:")]
    channels = [tuple(int(v) for v in c) for c in re.findall(r"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", block)]
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", text).group(1)), np.uint8)
    wide = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}   # bytes of each vertex format
    strides = {}
    for stream, offset, form, dimension in channels:
        if dimension & 15:
            strides[stream] = max(strides.get(stream, 0), offset + wide[form] * (dimension & 15))
    starts, at = {}, 0
    for stream in sorted(strides):
        starts[stream] = at
        at = (at + strides[stream] * count + 15) // 16 * 16

    def channel(index):
        if index >= len(channels) or not channels[index][3] & 15:
            return None
        stream, offset, form, dimension = channels[index]
        dimension &= 15
        size = wide[form] * dimension
        rows = raw[starts[stream]:starts[stream] + strides[stream] * count].reshape(count, strides[stream])[:, offset:offset + size]
        kind = {0: np.float32, 10: np.uint32, 11: np.int32, 8: np.uint16, 6: np.uint8}[form]
        return rows.copy().view(kind).reshape(count, dimension)

    indices = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", text).group(1)),
                            np.uint32 if "m_IndexFormat: 1" in text else np.uint16).astype(np.int64)
    bind = np.array([float(v) for v in re.findall(r"e\d\d: (\S+)", text[text.index("m_BindPose:"):text.index("m_BoneNameHashes:")])]).reshape(-1, 4, 4) \
        if "m_BindPose:" in text and "e00" in text else None
    return {"co": channel(POSITION), "no": channel(NORMAL), "uv": channel(UV0), "tri": indices.reshape(-1, 3),
            "weights": channel(WEIGHTS), "bones": channel(BONES), "bind": bind}


def to_blender(v):
    """Unity (x, y, z) to Blender (-x, -z, y): the character faces -Y and its left is +X. The turn mirrors, so triangles are flipped with it."""
    return np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1)
