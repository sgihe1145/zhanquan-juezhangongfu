using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Northline.Import
{
    // Reader for BuildMap.py's flat static GLB. Keeps Unity out of the binary and coordinate tests.
    public sealed class DistrictSource
    {
        public sealed class Part
        {
            public string Finish;
            public float[] Position, Normal, Color, UV;
            public int[] Triangles;
        }

        public sealed class Instance
        {
            public string Name;
            public int Mesh;
            public float[] Position, Rotation;
        }

        public sealed class Box
        {
            public float[] Center, Size;
            public float Yaw, Pitch;
        }

        public readonly List<Part[]> Meshes = new List<Part[]>();
        public readonly List<Instance> Nodes = new List<Instance>();
        public readonly List<Box> Boxes = new List<Box>();
        public readonly JObject Finishes;
        public int TriangleCount => Nodes.Sum(n => Meshes[n.Mesh].Sum(p => p.Triangles.Length / 3));

        public DistrictSource(string root)
        {
            string world = Path.Combine(root, "Client", "world");
            Finishes = JObject.Parse(File.ReadAllText(Path.Combine(root, "Tools", "materials.json")));
            using (var file = File.OpenRead(Path.Combine(world, "District.glb")))
            using (var reader = new BinaryReader(file))
            {
                if (reader.ReadUInt32() != 0x46546c67 || reader.ReadUInt32() != 2 ||
                    reader.ReadUInt32() != file.Length) throw new InvalidDataException("District GLB header");
                var doc = JObject.Parse(Encoding.UTF8.GetString(Chunk(reader, 0x4e4f534a)));
                var bin = Chunk(reader, 0x004e4942);
                foreach (var mesh in doc["meshes"])
                    Meshes.Add(mesh["primitives"].Select(p => ReadPart(doc, bin, p)).ToArray());
                foreach (var n in doc["nodes"])
                {
                    if (n["children"] != null || n["matrix"] != null || n["scale"] != null || n["mesh"] == null)
                        throw new InvalidDataException("Expected a flat District mesh instance");
                    var t = n["translation"]?.ToObject<float[]>() ?? new float[3];
                    var q = n["rotation"]?.ToObject<float[]>() ?? new float[] { 0, 0, 0, 1 };
                    Nodes.Add(new Instance {
                        Name = (string)n["name"], Mesh = (int)n["mesh"],
                        Position = new[] { t[0], t[1], -t[2] }, Rotation = new[] { -q[0], -q[1], q[2], q[3] }
                    });
                }
            }
            // BuildMap stores (x, ground distance, base height, width, depth, height, yaw[, pitch]).
            foreach (var row in JArray.Parse(File.ReadAllText(Path.Combine(world, "boxes.json"))))
            {
                var b = row.ToObject<float[]>();
                if (b.Length != 7 && b.Length != 8) throw new InvalidDataException("District collision format");
                Boxes.Add(new Box {
                    Center = new[] { b[0], b[2] + b[5] * 0.5f, b[1] }, Size = new[] { b[3], b[5], b[4] },
                    Yaw = -b[6], Pitch = b.Length == 8 ? -b[7] : 0f
                });
            }
        }

        static byte[] Chunk(BinaryReader reader, uint kind)
        {
            int size = reader.ReadInt32();
            if (reader.ReadUInt32() != kind || size < 0 || size > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new InvalidDataException("Invalid GLB chunk");
            return reader.ReadBytes(size);
        }

        static Array Data(JObject doc, byte[] bin, int id, string type, int width)
        {
            var acc = doc["accessors"][id];
            var view = doc["bufferViews"][(int)acc["bufferView"]];
            int count = checked((int)acc["count"] * width);
            int component = (int)acc["componentType"];
            int offset = (int?)acc["byteOffset"] ?? 0;
            int start = checked(((int?)view["byteOffset"] ?? 0) + offset);
            if ((string)acc["type"] != type || (int)view["buffer"] != 0 || view["byteStride"] != null ||
                acc["sparse"] != null || (width > 1 ? component != 5126 : component != 5123 && component != 5125))
                throw new InvalidDataException("Unsupported District accessor " + id);
            int bytes = checked(count * (component == 5123 ? 2 : 4));
            if (offset < 0 || bytes > (int)view["byteLength"] - offset || start < 0 || start > bin.Length - bytes)
                throw new InvalidDataException("Truncated District accessor " + id);
            if (component == 5123)
            {
                var shortIndices = new ushort[count];
                Buffer.BlockCopy(bin, start, shortIndices, 0, bytes);
                return Array.ConvertAll(shortIndices, i => (int)i);
            }
            Array result = component == 5126 ? (Array)new float[count] : new int[count];
            Buffer.BlockCopy(bin, start, result, 0, bytes);
            return result;
        }

        Part ReadPart(JObject doc, byte[] bin, JToken primitive)
        {
            var a = primitive["attributes"];
            var p = new Part {
                Finish = (string)doc["materials"][(int)primitive["material"]]["name"],
                Position = (float[])Data(doc, bin, (int)a["POSITION"], "VEC3", 3),
                Normal = (float[])Data(doc, bin, (int)a["NORMAL"], "VEC3", 3),
                Color = (float[])Data(doc, bin, (int)a["COLOR_0"], "VEC3", 3),
                UV = (float[])Data(doc, bin, (int)a["TEXCOORD_0"], "VEC2", 2),
                Triangles = (int[])Data(doc, bin, (int)primitive["indices"], "SCALAR", 1)
            };
            int count = p.Position.Length / 3;
            if (((int?)primitive["mode"] ?? 4) != 4 || p.Triangles.Length % 3 != 0 ||
                p.Normal.Length != count * 3 || p.Color.Length != count * 3 || p.UV.Length != count * 2 ||
                p.Triangles.Any(i => i < 0 || i >= count) ||
                (Finishes[p.Finish] == null && p.Finish != "Twig" && p.Finish != "Acrylic"))
                throw new InvalidDataException("Invalid mesh part " + p.Finish);
            // Godot looks down -Z. Unity looks down +Z. Reflect once, including winding and normals.
            for (int i = 0; i < count; ++i)
            {
                p.Position[3*i+2] *= -1;
                p.Normal[3*i+2] *= -1;
                p.UV[2*i+1] = 1f - p.UV[2*i+1];
            }
            for (int i = 0; i < p.Triangles.Length; i += 3)
            {
                int tmp = p.Triangles[i+1];
                p.Triangles[i+1] = p.Triangles[i+2];
                p.Triangles[i+2] = tmp;
            }
            return p;
        }
    }
}
