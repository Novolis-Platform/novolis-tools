using System.Globalization;
using System.Numerics;
using System.Text;
using Novolis.Cad.Query;

namespace Novolis.Cad.Cli;

internal static class CadCliDraw
{
    public static int Draw(
        string file,
        string output,
        string? views,
        string? title,
        string? name,
        bool json,
        Novolis.Cad.Primitives.CadClassificationFilter? classification = null) =>
        CadCliHost.Guard(() =>
        {
            var session = CadSession.Open(file);
            var mesh = Weld(name is null
                ? CadStlWriter.Collect(session.Document, classification: classification)
                : CadStlWriter.Collect(session.Document, session.RequireRoot(name).Id));
            if (mesh.TriangleCount == 0)
                throw new InvalidOperationException("Document has no drawable mesh.");

            var wanted = (views ?? "front,right,top")
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var sheet = Compose(mesh, wanted, title ?? session.Document.Name);
            var path = Path.GetFullPath(output);
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, sheet);
            if (json)
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { path, views = wanted, title = title ?? session.Document.Name }, CadCliHost.Json));
            else
                Console.WriteLine($"drawing={path}");
            return 0;
        });

    private static string Compose(Novolis.Math.Geometry.EditableMesh mesh, string[] views, string title)
    {
        var meshMin = mesh.Vertices[0];
        var meshMax = mesh.Vertices[0];
        foreach (var vertex in mesh.Vertices)
        {
            meshMin = Vector3.Min(meshMin, vertex);
            meshMax = Vector3.Max(meshMax, vertex);
        }

        var bounds = new CadQueryBounds(meshMin, meshMax);
        const float pageW = 420f;
        const float pageH = 297f;
        const float margin = 12f;
        var cols = views.Length <= 1 ? 1 : 2;
        var rows = (int)MathF.Ceiling(views.Length / (float)cols);
        var cellW = (pageW - margin * 2) / cols;
        var cellH = (pageH - 36f - margin) / rows;
        var sb = new StringBuilder();
        sb.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"420mm\" height=\"297mm\" viewBox=\"0 0 ");
        sb.Append(pageW.ToString(CultureInfo.InvariantCulture)).Append(' ');
        sb.Append(pageH.ToString(CultureInfo.InvariantCulture)).AppendLine("\">");
        sb.AppendLine("<rect width=\"100%\" height=\"100%\" fill=\"#f7f5ef\"/>");
        sb.Append("<rect x=\"6\" y=\"6\" width=\"408\" height=\"285\" fill=\"none\" stroke=\"#1c1c1c\" stroke-width=\"0.6\"/>");
        sb.Append("<text x=\"12\" y=\"16\" font-family=\"Segoe UI, sans-serif\" font-size=\"5\" fill=\"#1c1c1c\">");
        sb.Append(Escape(title));
        sb.AppendLine("</text>");
        sb.Append("<text x=\"12\" y=\"22\" font-family=\"Segoe UI, sans-serif\" font-size=\"3.2\" fill=\"#333\">");
        sb.Append(Escape($"meters  +Y up  size {Fmt(bounds.Size.X)} x {Fmt(bounds.Size.Y)} x {Fmt(bounds.Size.Z)}"));
        sb.AppendLine("</text>");

        for (var i = 0; i < views.Length; i++)
        {
            var col = i % cols;
            var row = i / cols;
            var x = margin + col * cellW;
            var y = 28f + row * cellH;
            DrawView(sb, mesh, views[i], x, y, cellW - 6f, cellH - 8f);
        }

        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static void DrawView(
        StringBuilder sb,
        Novolis.Math.Geometry.EditableMesh mesh,
        string view,
        float x,
        float y,
        float w,
        float h)
    {
        var projected = Project(mesh, view);
        var minU = projected.Min(p => p.U);
        var maxU = projected.Max(p => p.U);
        var minV = projected.Min(p => p.V);
        var maxV = projected.Max(p => p.V);
        var spanU = MathF.Max(maxU - minU, 1e-4f);
        var spanV = MathF.Max(maxV - minV, 1e-4f);
        var scale = MathF.Min((w - 16f) / spanU, (h - 16f) / spanV);
        float MapX(float u) => x + 8f + (u - minU) * scale;
        float MapY(float v) => y + h - 8f - (v - minV) * scale;

        sb.Append("<rect x=\"").Append(F(x)).Append("\" y=\"").Append(F(y)).Append("\" width=\"").Append(F(w));
        sb.Append("\" height=\"").Append(F(h)).AppendLine("\" fill=\"none\" stroke=\"#bbb\" stroke-width=\"0.2\"/>");
        sb.Append("<text x=\"").Append(F(x + 2f)).Append("\" y=\"").Append(F(y + 5f));
        sb.Append("\" font-family=\"Segoe UI, sans-serif\" font-size=\"3.4\" fill=\"#1c1c1c\">");
        sb.Append(Escape(view)).Append(' ').Append(Escape($"{Fmt(spanU)} x {Fmt(spanV)} m"));
        sb.AppendLine("</text>");

        var edges = FeatureEdges(mesh, view);
        sb.Append("<g fill=\"none\" stroke=\"#1c1c1c\" stroke-width=\"0.35\">");
        foreach (var (a, b) in edges)
        {
            var pa = Project(mesh.Vertices[a], view);
            var pb = Project(mesh.Vertices[b], view);
            if (MathF.Abs(pa.U - pb.U) < 1e-7f && MathF.Abs(pa.V - pb.V) < 1e-7f)
                continue;
            sb.Append("<line x1=\"").Append(F(MapX(pa.U))).Append("\" y1=\"").Append(F(MapY(pa.V)));
            sb.Append("\" x2=\"").Append(F(MapX(pb.U))).Append("\" y2=\"").Append(F(MapY(pb.V))).Append("\"/>");
        }

        sb.AppendLine("</g>");
    }

    private static List<(float U, float V)> Project(Novolis.Math.Geometry.EditableMesh mesh, string view)
    {
        var points = new List<(float U, float V)>(mesh.Vertices.Count);
        foreach (var vertex in mesh.Vertices)
            points.Add(Project(vertex, view));
        return points;
    }

    private static (float U, float V) Project(Vector3 p, string view) => view.Trim().ToLowerInvariant() switch
    {
        "front" => (p.X, p.Y),
        "back" => (-p.X, p.Y),
        "right" => (-p.Z, p.Y),
        "left" => (p.Z, p.Y),
        "top" => (p.X, -p.Z),
        "bottom" => (p.X, p.Z),
        _ => throw new ArgumentException($"Unknown view '{view}'. Use front, back, left, right, top, or bottom."),
    };

    private static Novolis.Math.Geometry.EditableMesh Weld(Novolis.Math.Geometry.EditableMesh mesh)
    {
        var map = new Dictionary<(int X, int Y, int Z), int>();
        var vertices = new List<Vector3>();
        var remap = new int[mesh.Vertices.Count];
        for (var i = 0; i < mesh.Vertices.Count; i++)
        {
            var p = mesh.Vertices[i];
            var key = ((int)MathF.Round(p.X * 100000f), (int)MathF.Round(p.Y * 100000f), (int)MathF.Round(p.Z * 100000f));
            if (!map.TryGetValue(key, out var id))
            {
                id = vertices.Count;
                map[key] = id;
                vertices.Add(p);
            }

            remap[i] = id;
        }

        var indices = new List<int>(mesh.Indices.Count);
        for (var i = 0; i < mesh.Indices.Count; i += 3)
        {
            var a = remap[mesh.Indices[i]];
            var b = remap[mesh.Indices[i + 1]];
            var c = remap[mesh.Indices[i + 2]];
            if (a == b || b == c || c == a)
                continue;
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        return new Novolis.Math.Geometry.EditableMesh(vertices, indices);
    }

    private static List<(int A, int B)> FeatureEdges(Novolis.Math.Geometry.EditableMesh mesh, string view)
    {
        var faces = new Dictionary<(int, int), List<Vector3>>();
        for (var i = 0; i < mesh.Indices.Count; i += 3)
        {
            var ia = mesh.Indices[i];
            var ib = mesh.Indices[i + 1];
            var ic = mesh.Indices[i + 2];
            var normal = Vector3.Cross(mesh.Vertices[ib] - mesh.Vertices[ia], mesh.Vertices[ic] - mesh.Vertices[ia]);
            if (normal.LengthSquared() < 1e-16f)
                continue;
            normal = Vector3.Normalize(normal);
            AddFace(faces, ia, ib, normal);
            AddFace(faces, ib, ic, normal);
            AddFace(faces, ic, ia, normal);
        }

        var towardCamera = TowardCamera(view);
        var edges = new List<(int A, int B)>();
        foreach (var (edge, normals) in faces)
        {
            if (normals.Count == 1)
            {
                edges.Add(edge);
                continue;
            }

            var crease = Vector3.Dot(normals[0], normals[1]) < 0.68f;
            var left = Vector3.Dot(normals[0], towardCamera) > 0f;
            var right = Vector3.Dot(normals[1], towardCamera) > 0f;
            if (crease || left != right)
                edges.Add(edge);
        }

        return edges;
    }

    private static void AddFace(Dictionary<(int, int), List<Vector3>> faces, int a, int b, Vector3 normal)
    {
        var key = a < b ? (a, b) : (b, a);
        if (!faces.TryGetValue(key, out var list))
        {
            list = [];
            faces[key] = list;
        }

        list.Add(normal);
    }

    private static Vector3 TowardCamera(string view) => view.Trim().ToLowerInvariant() switch
    {
        "front" => -Vector3.UnitZ,
        "back" => Vector3.UnitZ,
        "right" => Vector3.UnitX,
        "left" => -Vector3.UnitX,
        "top" => Vector3.UnitY,
        "bottom" => -Vector3.UnitY,
        _ => Vector3.UnitZ,
    };

    private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Fmt(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Escape(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal);
}
