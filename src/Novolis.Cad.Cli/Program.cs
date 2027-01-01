using System.CommandLine;
using System.Globalization;
using Novolis.Cad.Cli;
using Novolis.Cad.Primitives;
using Novolis.Cad.Query;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
CadJson.Options.NewLine = "\n";

var root = new RootCommand("novolis-cad — conversational CAD modeling, inspect, edit, import, export, and technical drawings.");

var jsonOption = new Option<bool>("--json") { Description = "Write a JSON report for the next modeling step." };

root.Subcommands.Add(Cmd("commands", "List every command.", jsonOption, parse => CadCliCatalog.Commands(parse.GetValue(jsonOption))));
root.Subcommands.Add(Cmd("formats", "List import and export formats.", jsonOption, parse => CadCliCatalog.Formats(parse.GetValue(jsonOption))));

var positionFile = Arg("path", "Assembly document.");
var setPositions = Opt("--set", "Save comma-separated instance=percent assignments, for example iris/outer=50%.");
var position = new Command("position", "List or set independent assembly positions.");
position.Arguments.Add(positionFile);
position.Options.Add(setPositions);
position.Options.Add(jsonOption);
position.SetAction(parse => CadCliPosition.Run(parse.GetValue(positionFile)!, parse.GetValue(setPositions), parse.GetValue(jsonOption)));
root.Subcommands.Add(position);

var newOut = ReqOpt("--out", "Output .cadjson path.");
var newName = Opt("--name", "Document name.");
var create = new Command("new", "Create an empty .cadjson document.");
create.Options.Add(newOut);
create.Options.Add(newName);
create.Options.Add(jsonOption);
create.SetAction(parse => CadCliModel.New(parse.GetValue(newOut)!, parse.GetValue(newName), parse.GetValue(jsonOption)));
root.Subcommands.Add(create);

var importPath = Arg("path", "Source .cadjson, .dxf, .stl, .obj, .step, or .stp.");
var importOut = ReqOpt("--out", "Output .cadjson path.");
var importName = Opt("--name", "Document or mesh name.");
var importMerge = new Option<bool>("--merge") { Description = "Copy a .cadjson unit into --out as ordinary entities." };
var importAt = Opt("--at", "Merge placement x,y,z in meters.");
var importYaw = new Option<float?>("--yaw") { Description = "Merge yaw in degrees about +Y." };
var import = new Command("import", "Import .cadjson, .dxf, .stl, .obj, .step, or .stp. An existing --out .cadjson receives a mesh. --merge copies a cadjson unit in raw form.");
import.Arguments.Add(importPath);
import.Options.Add(importOut);
import.Options.Add(importName);
import.Options.Add(importMerge);
import.Options.Add(importAt);
import.Options.Add(importYaw);
import.Options.Add(jsonOption);
import.SetAction(parse => CadCliImport.Import(
    parse.GetValue(importPath)!,
    parse.GetValue(importOut)!,
    parse.GetValue(importName),
    parse.GetValue(jsonOption),
    parse.GetValue(importMerge),
    parse.GetValue(importAt),
    parse.GetValue(importYaw)));
root.Subcommands.Add(import);

var insertPath = Arg("path", "Parent .cadjson path.");
var insertFrom = ReqOpt("--from", "Unit .cadjson path.");
var insertName = ReqOpt("--name", "Insert name. Resolve prefixes child names with this.");
var insertAt = Opt("--at", "Placement x,y,z in meters. Default 0,0,0.");
var insertYaw = new Option<float?>("--yaw") { Description = "Yaw in degrees about +Y." };
var insertOut = Opt("--out", "Optional output .cadjson path.");
var insert = new Command("insert", "Place a relative unit file. The parent stays unresolved until resolve.");
insert.Arguments.Add(insertPath);
insert.Options.Add(insertFrom);
insert.Options.Add(insertName);
insert.Options.Add(insertAt);
insert.Options.Add(insertYaw);
insert.Options.Add(insertOut);
insert.Options.Add(jsonOption);
insert.SetAction(parse => CadCliInsert.Insert(
    parse.GetValue(insertPath)!,
    parse.GetValue(insertFrom)!,
    parse.GetValue(insertName)!,
    parse.GetValue(insertAt),
    parse.GetValue(insertYaw),
    parse.GetValue(insertOut),
    parse.GetValue(jsonOption)));
root.Subcommands.Add(insert);

var resolvePath = Arg("path", "Path to a .cadjson file.");
var resolveOut = Opt("--out", "Optional output .cadjson path.");
var resolve = new Command("resolve", "Flatten insert placements into one self-contained .cadjson.");
resolve.Arguments.Add(resolvePath);
resolve.Options.Add(resolveOut);
resolve.Options.Add(jsonOption);
resolve.SetAction(parse => CadCliInsert.Resolve(parse.GetValue(resolvePath)!, parse.GetValue(resolveOut), parse.GetValue(jsonOption)));
root.Subcommands.Add(resolve);

var convertPath = Arg("path", "Source .cadjson, .dxf, .stl, .obj, .step, or .stp.");
var convertOut = ReqOpt("--out", "Output .cadjson, .stl, .obj, .step, .stp, or .dxf.");
var convertName = Opt("--name", "Document or mesh name.");
var convert = new Command("convert", "Convert between cadjson, DXF, STL, OBJ, and STEP through a cadjson document.");
convert.Arguments.Add(convertPath);
convert.Options.Add(convertOut);
convert.Options.Add(convertName);
convert.Options.Add(jsonOption);
convert.SetAction(parse => CadCliConvert.Convert(parse.GetValue(convertPath)!, parse.GetValue(convertOut)!, parse.GetValue(convertName), parse.GetValue(jsonOption)));
root.Subcommands.Add(convert);

AddInspect(root, jsonOption);
AddModel(root, jsonOption);
AddExport(root, jsonOption);
AddRun(root);

return await root.Parse(args).InvokeAsync().ConfigureAwait(false);

static void AddInspect(RootCommand root, Option<bool> jsonOption)
{
    var describePath = Arg("path", "Path to a .cadjson file.");
    var describeName = Opt("--name", "Optional solid whose faces should be listed.");
    var describe = new Command("describe", "Print a compact summary of a .cadjson document.");
    describe.Arguments.Add(describePath);
    describe.Options.Add(describeName);
    describe.Options.Add(jsonOption);
    describe.SetAction(parse => CadCliApp.Describe(parse.GetValue(describePath)!, parse.GetValue(describeName), parse.GetValue(jsonOption)));
    root.Subcommands.Add(describe);

    var findPath = Arg("path", "Path to a .cadjson file.");
    var findKind = Opt("--kind", "Entity kind filter.");
    var findName = Opt("--name", "Name substring filter.");
    var find = new Command("find", "Find entities by kind and/or name.");
    find.Arguments.Add(findPath);
    find.Options.Add(findKind);
    find.Options.Add(findName);
    find.Options.Add(jsonOption);
    find.SetAction(parse => CadCliApp.Find(parse.GetValue(findPath)!, parse.GetValue(findKind), parse.GetValue(findName), parse.GetValue(jsonOption)));
    root.Subcommands.Add(find);

    var selectPath = Arg("path", "Path to a .cadjson file.");
    var selectSpaces = Opt("--space", "Comma-separated space names to include.");
    var selectLayers = Opt("--layer", "Comma-separated layer names to include.");
    var selectTags = Opt("--tag", "Comma-separated tags to include.");
    var selectExcludeSpaces = Opt("--exclude-space", "Comma-separated space names to exclude.");
    var selectExcludeLayers = Opt("--exclude-layer", "Comma-separated layer names to exclude.");
    var selectExcludeTags = Opt("--exclude-tag", "Comma-separated tags to exclude.");
    var selectAllTags = new Option<bool>("--all-tags") { Description = "Require every included tag." };
    var selectName = Opt("--name", "Exact entity name.");
    var selectContains = Opt("--contains", "Name substring.");
    var selectKind = Opt("--kind", "Entity kind filter.");
    var selectProperty = Opt("--property", "properties key, for example fabPartId or role.");
    var selectValue = Opt("--value", "Optional properties value for --property.");
    var selectRelated = new Option<bool>("--related") { Description = "Include descendants linked by parentId or physicalRelationship." };
    var select = new Command("select", "Select entities by name, kind, property, layer, space, and tag.");
    select.Arguments.Add(selectPath);
    select.Options.Add(selectName);
    select.Options.Add(selectContains);
    select.Options.Add(selectKind);
    select.Options.Add(selectProperty);
    select.Options.Add(selectValue);
    select.Options.Add(selectRelated);
    select.Options.Add(selectSpaces);
    select.Options.Add(selectLayers);
    select.Options.Add(selectTags);
    select.Options.Add(selectExcludeSpaces);
    select.Options.Add(selectExcludeLayers);
    select.Options.Add(selectExcludeTags);
    select.Options.Add(selectAllTags);
    select.Options.Add(jsonOption);
    select.SetAction(parse => CadCliApp.Select(
        parse.GetValue(selectPath)!,
        parse.GetValue(selectSpaces),
        parse.GetValue(selectLayers),
        parse.GetValue(selectTags),
        parse.GetValue(selectExcludeSpaces),
        parse.GetValue(selectExcludeLayers),
        parse.GetValue(selectExcludeTags),
        parse.GetValue(selectAllTags),
        parse.GetValue(jsonOption),
        parse.GetValue(selectName),
        parse.GetValue(selectContains),
        parse.GetValue(selectKind),
        parse.GetValue(selectProperty),
        parse.GetValue(selectValue),
        parse.GetValue(selectRelated)));
    root.Subcommands.Add(select);

    var isolatePath = Arg("path", "Path to a .cadjson file.");
    var isolateOut = ReqOpt("--out", "Output working-set .cadjson path.");
    var isolateName = Opt("--name", "Exact entity name.");
    var isolateContains = Opt("--contains", "Name substring.");
    var isolateKind = Opt("--kind", "Entity kind filter.");
    var isolateProperty = Opt("--property", "properties key, for example fabPartId or role.");
    var isolateValue = Opt("--value", "Optional properties value for --property.");
    var isolateRelated = new Option<bool>("--related") { Description = "Include descendants linked by parentId or physicalRelationship." };
    var isolateSpaces = Opt("--space", "Comma-separated space names to include.");
    var isolateLayers = Opt("--layer", "Comma-separated layer names to include.");
    var isolateTags = Opt("--tag", "Comma-separated tags to include.");
    var isolateLocal = new Option<bool>("--local") { Description = "Rebase the working set into local space. Commit maps it back to document space." };
    var isolate = new Command("isolate", "Copy a working set into a small .cadjson.");
    isolate.Arguments.Add(isolatePath);
    isolate.Options.Add(isolateOut);
    isolate.Options.Add(isolateName);
    isolate.Options.Add(isolateContains);
    isolate.Options.Add(isolateKind);
    isolate.Options.Add(isolateProperty);
    isolate.Options.Add(isolateValue);
    isolate.Options.Add(isolateRelated);
    isolate.Options.Add(isolateSpaces);
    isolate.Options.Add(isolateLayers);
    isolate.Options.Add(isolateTags);
    isolate.Options.Add(isolateLocal);
    isolate.Options.Add(jsonOption);
    isolate.SetAction(parse => CadCliApp.Isolate(
        parse.GetValue(isolatePath)!,
        parse.GetValue(isolateOut)!,
        parse.GetValue(isolateName),
        parse.GetValue(isolateContains),
        parse.GetValue(isolateKind),
        parse.GetValue(isolateProperty),
        parse.GetValue(isolateValue),
        parse.GetValue(isolateRelated),
        parse.GetValue(isolateSpaces),
        parse.GetValue(isolateLayers),
        parse.GetValue(isolateTags),
        parse.GetValue(isolateLocal),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(isolate);

    var commitPath = Arg("path", "Parent .cadjson file.");
    var commitFrom = ReqOpt("--from", "Isolated working-set .cadjson.");
    var commitOut = Opt("--out", "Optional output path. Defaults to the parent file.");
    var commit = new Command("commit", "Write an isolated working set back into the parent document.");
    commit.Arguments.Add(commitPath);
    commit.Options.Add(commitFrom);
    commit.Options.Add(commitOut);
    commit.Options.Add(jsonOption);
    commit.SetAction(parse => CadCliApp.Commit(
        parse.GetValue(commitPath)!,
        parse.GetValue(commitFrom)!,
        parse.GetValue(commitOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(commit);

    var boundsPath = Arg("path", "Path to a .cadjson file.");
    var boundsName = Opt("--name", "Optional solid name.");
    var bounds = new Command("bounds", "Measure the document or one named solid.");
    bounds.Arguments.Add(boundsPath);
    bounds.Options.Add(boundsName);
    bounds.Options.Add(jsonOption);
    bounds.SetAction(parse => CadCliApp.Bounds(parse.GetValue(boundsPath)!, parse.GetValue(boundsName), parse.GetValue(jsonOption)));
    root.Subcommands.Add(bounds);

    var measurePath = Arg("path", "Path to a .cadjson file.");
    var measureName = Opt("--name", "Optional solid name.");
    var measureFluid = Opt("--fluid", "freshwater, seawater, or density in kg/m³. Default freshwater.");
    var measure = new Command("measure", "Report volume, area, mass, weight, centroid, and buoyancy.");
    measure.Arguments.Add(measurePath);
    measure.Options.Add(measureName);
    measure.Options.Add(measureFluid);
    var measureClass = AddClassificationOptions(measure);
    measure.Options.Add(jsonOption);
    measure.SetAction(parse => CadCliApp.Measure(
        parse.GetValue(measurePath)!,
        parse.GetValue(measureName),
        parse.GetValue(measureFluid),
        parse.GetValue(jsonOption),
        parse.GetValue(measureClass.Spaces),
        parse.GetValue(measureClass.Layers),
        parse.GetValue(measureClass.Tags),
        parse.GetValue(measureClass.ExcludeSpaces),
        parse.GetValue(measureClass.ExcludeLayers),
        parse.GetValue(measureClass.ExcludeTags),
        parse.GetValue(measureClass.AllTags)));
    root.Subcommands.Add(measure);

    var jointPath = Arg("path", "Path to a .cadjson file.");
    var jointA = Arg("a", "First live solid name.");
    var jointB = Arg("b", "Second live solid name.");
    var joint = new Command("joint", "Report the closest gap between two live named solids, in millimetres.");
    joint.Arguments.Add(jointPath);
    joint.Arguments.Add(jointA);
    joint.Arguments.Add(jointB);
    joint.Options.Add(jsonOption);
    joint.SetAction(parse => CadCliApp.Joint(
        parse.GetValue(jointPath)!,
        parse.GetValue(jointA)!,
        parse.GetValue(jointB)!,
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(joint);

    var validatePath = Arg("path", "Path to a .cadjson file.");
    var validate = new Command("validate", "Treat remaining solids as colliders and check mesh health and intersections.");
    validate.Arguments.Add(validatePath);
    var validateClass = AddClassificationOptions(validate);
    var validatePosition = Opt("--position", "Check instance=percent assignments without saving.");
    var steps = new Option<int>("--steps") { Description = "Sample the motion from saved to requested positions in N intervals." };
    validate.Options.Add(steps);
    validate.Options.Add(validatePosition);
    validate.Options.Add(jsonOption);
    validate.SetAction(parse => CadCliApp.Validate(
        parse.GetValue(validatePath)!,
        parse.GetValue(jsonOption),
        parse.GetValue(validateClass.Spaces),
        parse.GetValue(validateClass.Layers),
        parse.GetValue(validateClass.Tags),
        parse.GetValue(validateClass.ExcludeSpaces),
        parse.GetValue(validateClass.ExcludeLayers),
        parse.GetValue(validateClass.ExcludeTags),
        parse.GetValue(validateClass.AllTags), parse.GetValue(validatePosition), parse.GetValue(steps)));
    root.Subcommands.Add(validate);

    var cadspecPath = new Argument<string?>("path") { Description = "Path to a .cadspec file.", Arity = ArgumentArity.ZeroOrOne };
    var cadspecModel = Opt("--model", "Optional .cadjson path. Default is cadspec.document beside the spec.");
    var cadspecEmit = Opt("--emit", "Write a measured .cadspec from this .cadjson.");
    var cadspecOut = Opt("--out", "Output .cadspec path for --emit.");
    var cadspec = new Command("cadspec", "Check a CAD document against a bounds spec, or emit a measured spec.");
    cadspec.Arguments.Add(cadspecPath);
    cadspec.Options.Add(cadspecModel);
    cadspec.Options.Add(cadspecEmit);
    cadspec.Options.Add(cadspecOut);
    cadspec.Options.Add(jsonOption);
    cadspec.SetAction(parse => CadCliApp.CadSpec(
        parse.GetValue(cadspecPath),
        parse.GetValue(cadspecModel),
        parse.GetValue(jsonOption),
        parse.GetValue(cadspecEmit),
        parse.GetValue(cadspecOut)));
    root.Subcommands.Add(cadspec);

    var facesPath = Arg("path", "Path to a .cadjson file.");
    var facesName = ReqOpt("--name", "Solid name.");
    var faces = new Command("faces", "List named faces on a solid.");
    faces.Arguments.Add(facesPath);
    faces.Options.Add(facesName);
    faces.Options.Add(jsonOption);
    faces.SetAction(parse => CadCliApp.Faces(parse.GetValue(facesPath)!, parse.GetValue(facesName)!, parse.GetValue(jsonOption)));
    root.Subcommands.Add(faces);

    var treePath = Arg("path", "Path to a .cadjson file.");
    var tree = new Command("tree", "List root solids an edit command can select.");
    tree.Arguments.Add(treePath);
    tree.Options.Add(jsonOption);
    tree.SetAction(parse => CadCliApp.Tree(parse.GetValue(treePath)!, parse.GetValue(jsonOption)));
    root.Subcommands.Add(tree);
}

static void AddModel(RootCommand root, Option<bool> jsonOption)
{
    var shellFile = Arg("file", "Path to a .cadjson file.");
    var shellName = ReqOpt("--name", "Name of the shell feature to extend.");
    var shellTool = ReqOpt("--with", "Name of a separate primitive or mesh root.");
    var shellOut = Opt("--out", "Optional output path.");
    var shellExtend = new Command("extend-shell", "Union an added solid with shell stock before hollowing.");
    shellExtend.Arguments.Add(shellFile);
    shellExtend.Options.Add(shellName);
    shellExtend.Options.Add(shellTool);
    shellExtend.Options.Add(shellOut);
    shellExtend.Options.Add(jsonOption);
    shellExtend.SetAction(parse => CadCliShape.ExtendShell(parse.GetValue(shellFile)!, parse.GetValue(shellName)!, parse.GetValue(shellTool)!, parse.GetValue(shellOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(shellExtend);
    var file = Arg("file", "Existing or new .cadjson path.");
    var output = Opt("--out", "Optional output path. Defaults to the input file.");
    var name = ReqOpt("--name", "Root solid name.");

    var addShape = Arg("shape", "box, cylinder, sphere, cone, wedge, tube, or pyramid.");
    var add = new Command("add", "Add a primitive solid.");
    var addWidth = Num("--width");
    var addDepth = Num("--depth");
    var addHeight = Num("--height");
    var addDiameter = Num("--diameter");
    var addOuter = Num("--outer");
    var addInner = Num("--inner");
    var addX = Num("--x");
    var addY = Num("--y");
    var addZ = Num("--z");
    var addRgb = Opt("--rgb", "Color r,g,b in 0-1.");
    add.Arguments.Add(file);
    add.Arguments.Add(addShape);
    add.Options.Add(name);
    add.Options.Add(addWidth);
    add.Options.Add(addDepth);
    add.Options.Add(addHeight);
    add.Options.Add(addDiameter);
    add.Options.Add(addOuter);
    add.Options.Add(addInner);
    add.Options.Add(addX);
    add.Options.Add(addY);
    add.Options.Add(addZ);
    add.Options.Add(addRgb);
    add.Options.Add(output);
    add.Options.Add(jsonOption);
    add.SetAction(parse => CadCliModel.Add(
        parse.GetValue(file)!,
        parse.GetValue(addShape)!,
        parse.GetValue(name)!,
        parse.GetValue(addWidth),
        parse.GetValue(addDepth),
        parse.GetValue(addHeight),
        parse.GetValue(addDiameter),
        parse.GetValue(addOuter),
        parse.GetValue(addInner),
        parse.GetValue(addX),
        parse.GetValue(addY),
        parse.GetValue(addZ),
        parse.GetValue(addRgb),
        parse.GetValue(output),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(add);

    var holeFile = Arg("file", "Path to a .cadjson file.");
    var holeName = ReqOpt("--name", "Root solid name.");
    var holeFace = ReqOpt("--face", "Face name.");
    var holeDiameter = ReqNum("--diameter");
    var holeDepth = Num("--depth");
    var holeDx = Num("--dx");
    var holeDy = Num("--dy");
    var holeDeg = Num("--degrees");
    var holeOut = Opt("--out", "Optional output path.");
    var hole = new Command("hole", "Cut a circular hole on a named face.");
    hole.Arguments.Add(holeFile);
    hole.Options.Add(holeName);
    hole.Options.Add(holeFace);
    hole.Options.Add(holeDiameter);
    hole.Options.Add(holeDepth);
    hole.Options.Add(holeDx);
    hole.Options.Add(holeDy);
    hole.Options.Add(holeDeg);
    hole.Options.Add(holeOut);
    hole.Options.Add(jsonOption);
    hole.SetAction(parse => CadCliModel.Hole(
        parse.GetValue(holeFile)!,
        parse.GetValue(holeName)!,
        parse.GetValue(holeFace)!,
        parse.GetValue(holeDiameter)!.Value,
        parse.GetValue(holeDepth),
        parse.GetValue(holeDx) ?? 0f,
        parse.GetValue(holeDy) ?? 0f,
        parse.GetValue(holeDeg),
        parse.GetValue(holeOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(hole);

    var manFile = Arg("file", "Existing or new .cadjson path.");
    var manName = ReqOpt("--name", "Mannequin name.");
    var manPose = Opt("--pose", "stand, sit, crouch, or reach.");
    var manHeight = Num("--height");
    var manX = Num("--x");
    var manY = Num("--y");
    var manZ = Num("--z");
    var manYaw = Num("--yaw");
    var manExpress = Opt("--express", "Optional joint assignments, e.g. leftKnee=95.");
    var manOut = Opt("--out", "Optional output path.");
    var mannequin = new Command("mannequin", "Insert or update a painter mannequin reference.");
    mannequin.Arguments.Add(manFile);
    mannequin.Options.Add(manName);
    mannequin.Options.Add(manPose);
    mannequin.Options.Add(manHeight);
    mannequin.Options.Add(manX);
    mannequin.Options.Add(manY);
    mannequin.Options.Add(manZ);
    mannequin.Options.Add(manYaw);
    mannequin.Options.Add(manExpress);
    mannequin.Options.Add(manOut);
    mannequin.Options.Add(jsonOption);
    mannequin.SetAction(parse => CadCliModel.Mannequin(
        parse.GetValue(manFile)!,
        parse.GetValue(manName)!,
        parse.GetValue(manPose),
        parse.GetValue(manHeight),
        parse.GetValue(manX),
        parse.GetValue(manY),
        parse.GetValue(manZ),
        parse.GetValue(manYaw),
        parse.GetValue(manExpress),
        parse.GetValue(manOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(mannequin);

    var poseFile = Arg("file", "Path to a .cadjson file.");
    var poseName = ReqOpt("--name", "Mannequin name.");
    var poseValue = ReqOpt("--pose", "stand, sit, crouch, or reach.");
    var poseExpress = Opt("--express", "Optional joint assignments after the pose.");
    var poseOut = Opt("--out", "Optional output path.");
    var pose = new Command("pose", "Set a mannequin pose.");
    pose.Arguments.Add(poseFile);
    pose.Options.Add(poseName);
    pose.Options.Add(poseValue);
    pose.Options.Add(poseExpress);
    pose.Options.Add(poseOut);
    pose.Options.Add(jsonOption);
    pose.SetAction(parse => CadCliModel.Pose(
        parse.GetValue(poseFile)!,
        parse.GetValue(poseName)!,
        parse.GetValue(poseValue)!,
        parse.GetValue(poseExpress),
        parse.GetValue(poseOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(pose);

    var exFile = Arg("file", "Path to a .cadjson file.");
    var exName = ReqOpt("--name", "Root solid name.");
    var exFace = ReqOpt("--face", "Face name.");
    var exSketch = ReqOpt("--sketch", "rect, circle, slot, ellipse, or polygon.");
    var extrude = new Command("extrude", "Extrude or cut a sketch on a named face.");
    var exWidth = Num("--width");
    var exHeight = Num("--height");
    var exDiameter = Num("--diameter");
    var exLength = Num("--length");
    var exPoints = Opt("--points", "Polygon points x,y;x,y;x,y.");
    var exAmount = Num("--amount");
    var exThrough = new Option<bool>("--through") { Description = "Cut through the host." };
    var exCut = new Option<bool>("--cut") { Description = "Subtract the extrusion instead of joining it." };
    var exDx = Num("--dx");
    var exDy = Num("--dy");
    var exDeg = Num("--degrees");
    var exOut = Opt("--out", "Optional output path.");
    extrude.Arguments.Add(exFile);
    extrude.Options.Add(exName);
    extrude.Options.Add(exFace);
    extrude.Options.Add(exSketch);
    extrude.Options.Add(exWidth);
    extrude.Options.Add(exHeight);
    extrude.Options.Add(exDiameter);
    extrude.Options.Add(exLength);
    extrude.Options.Add(exPoints);
    extrude.Options.Add(exAmount);
    extrude.Options.Add(exThrough);
    extrude.Options.Add(exCut);
    extrude.Options.Add(exDx);
    extrude.Options.Add(exDy);
    extrude.Options.Add(exDeg);
    extrude.Options.Add(exOut);
    extrude.Options.Add(jsonOption);
    extrude.SetAction(parse => CadCliModel.Extrude(
        parse.GetValue(exFile)!,
        parse.GetValue(exName)!,
        parse.GetValue(exFace)!,
        parse.GetValue(exSketch)!,
        parse.GetValue(exWidth),
        parse.GetValue(exHeight),
        parse.GetValue(exDiameter),
        parse.GetValue(exLength),
        parse.GetValue(exPoints),
        parse.GetValue(exAmount),
        parse.GetValue(exThrough),
        parse.GetValue(exCut),
        parse.GetValue(exDx) ?? 0f,
        parse.GetValue(exDy) ?? 0f,
        parse.GetValue(exDeg),
        parse.GetValue(exOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(extrude);

    AddBoolean(root, jsonOption, "cut", "Subtract --with from --name.", CadBooleanOp.Subtract);
    AddBoolean(root, jsonOption, "union", "Union --name with --with.", CadBooleanOp.Union);
    AddBoolean(root, jsonOption, "intersect", "Intersect --name with --with.", CadBooleanOp.Intersect);

    var placeFile = Arg("file", "Path to a .cadjson file.");
    var place = new Command("place", "Sit a named solid on another solid's face.");
    var placeName = ReqOpt("--name", "Part to move.");
    var placeOn = ReqOpt("--on", "Host solid.");
    var placeFace = ReqOpt("--face", "Host face.");
    var placeDx = Num("--dx");
    var placeDy = Num("--dy");
    var placeDeg = Num("--degrees");
    var placeOut = Opt("--out", "Optional output path.");
    place.Arguments.Add(placeFile);
    place.Options.Add(placeName);
    place.Options.Add(placeOn);
    place.Options.Add(placeFace);
    place.Options.Add(placeDx);
    place.Options.Add(placeDy);
    place.Options.Add(placeDeg);
    place.Options.Add(placeOut);
    place.Options.Add(jsonOption);
    place.SetAction(parse => CadCliModel.Place(
        parse.GetValue(placeFile)!,
        parse.GetValue(placeName)!,
        parse.GetValue(placeOn)!,
        parse.GetValue(placeFace)!,
        parse.GetValue(placeDx) ?? 0f,
        parse.GetValue(placeDy) ?? 0f,
        parse.GetValue(placeDeg),
        parse.GetValue(placeOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(place);

    var weldFile = Arg("file", "Path to a .cadjson file.");
    var weldNames = ReqOpt("--names", "Comma-separated root names.");
    var weldOut = Opt("--out", "Optional output path.");
    var weld = new Command("weld", "Union touching named solids.");
    weld.Arguments.Add(weldFile);
    weld.Options.Add(weldNames);
    weld.Options.Add(weldOut);
    weld.Options.Add(jsonOption);
    weld.SetAction(parse => CadCliModel.Weld(parse.GetValue(weldFile)!, parse.GetValue(weldNames)!, parse.GetValue(weldOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(weld);

    var moveFile = Arg("file", "Path to a .cadjson file.");
    var move = new Command("move", "Translate a named solid.");
    var moveName = ReqOpt("--name", "Root solid name.");
    var moveX = Num("--x");
    var moveY = Num("--y");
    var moveZ = Num("--z");
    var moveOut = Opt("--out", "Optional output path.");
    move.Arguments.Add(moveFile);
    move.Options.Add(moveName);
    move.Options.Add(moveX);
    move.Options.Add(moveY);
    move.Options.Add(moveZ);
    move.Options.Add(moveOut);
    move.Options.Add(jsonOption);
    move.SetAction(parse => CadCliModel.Move(
        parse.GetValue(moveFile)!,
        parse.GetValue(moveName)!,
        parse.GetValue(moveX) ?? 0f,
        parse.GetValue(moveY) ?? 0f,
        parse.GetValue(moveZ) ?? 0f,
        parse.GetValue(moveOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(move);

    var scaleFile = Arg("file", "Path to a standalone mesh-and-box .cadjson unit.");
    var scaleFactor = ReqNum("--factor");
    var scaleX = Num("--pivot-x");
    var scaleY = Num("--pivot-y");
    var scaleZ = Num("--pivot-z");
    var scaleOut = ReqOpt("--out", "Output .cadjson path for the size variant.");
    var scaleName = Opt("--name", "Optional name for the size variant.");
    var scale = new Command("scale-unit", "Uniformly scale an unlinked mesh-and-box unit about a pivot.");
    scale.Arguments.Add(scaleFile);
    scale.Options.Add(scaleFactor);
    scale.Options.Add(scaleX);
    scale.Options.Add(scaleY);
    scale.Options.Add(scaleZ);
    scale.Options.Add(scaleOut);
    scale.Options.Add(scaleName);
    scale.Options.Add(jsonOption);
    scale.SetAction(parse => CadCliModel.ScaleUnit(
        parse.GetValue(scaleFile)!, parse.GetValue(scaleFactor)!.Value,
        parse.GetValue(scaleX) ?? 0f, parse.GetValue(scaleY) ?? 0f, parse.GetValue(scaleZ) ?? 0f,
        parse.GetValue(scaleOut)!, parse.GetValue(scaleName), parse.GetValue(jsonOption)));
    root.Subcommands.Add(scale);

    var rotFile = Arg("file", "Path to a .cadjson file.");
    var rot = new Command("rotate", "Rotate a named solid around its bounds center.");
    var rotName = ReqOpt("--name", "Root solid name.");
    var rotAxis = ReqOpt("--axis", "x, y, z, -x, -y, or -z.");
    var rotDeg = ReqNum("--degrees");
    var rotOut = Opt("--out", "Optional output path.");
    rot.Arguments.Add(rotFile);
    rot.Options.Add(rotName);
    rot.Options.Add(rotAxis);
    rot.Options.Add(rotDeg);
    rot.Options.Add(rotOut);
    rot.Options.Add(jsonOption);
    rot.SetAction(parse => CadCliModel.Rotate(
        parse.GetValue(rotFile)!,
        parse.GetValue(rotName)!,
        parse.GetValue(rotAxis)!,
        parse.GetValue(rotDeg)!.Value,
        parse.GetValue(rotOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(rot);

    var mirFile = Arg("file", "Path to a .cadjson file.");
    var mir = new Command("mirror", "Mirror a named solid, optionally keeping the original.");
    var mirName = ReqOpt("--name", "Root solid name.");
    var mirPlane = Opt("--plane", "yz, xz, or yx. Default yz.");
    var mirOut = Opt("--out", "Optional output path.");
    var mirCopy = Opt("--copy-as", "Create a mirrored copy under this name, retaining the original.");
    mir.Arguments.Add(mirFile);
    mir.Options.Add(mirName);
    mir.Options.Add(mirPlane);
    mir.Options.Add(mirOut);
    mir.Options.Add(mirCopy);
    mir.Options.Add(jsonOption);
    mir.SetAction(parse => CadCliModel.Mirror(
        parse.GetValue(mirFile)!,
        parse.GetValue(mirName)!,
        parse.GetValue(mirPlane) ?? "yz",
        parse.GetValue(mirOut),
        parse.GetValue(jsonOption),
        parse.GetValue(mirCopy)));
    root.Subcommands.Add(mir);

    var loftFile = Arg("file", "Path to a .cadjson file.");
    var loftName = ReqOpt("--name", "Name for the resulting solid.");
    var loftProfiles = ReqOpt("--profiles", "Comma-separated existing profile names, in station order.");
    var loftOut = Opt("--out", "Optional output path.");
    var loft = new Command("loft", "Loft between ordered, existing sketch profiles with consistently wound caps.");
    loft.Arguments.Add(loftFile);
    loft.Options.Add(loftName);
    loft.Options.Add(loftProfiles);
    loft.Options.Add(loftOut);
    loft.Options.Add(jsonOption);
    loft.SetAction(parse => CadCliModel.Loft(parse.GetValue(loftFile)!, parse.GetValue(loftName)!, parse.GetValue(loftProfiles)!, parse.GetValue(loftOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(loft);

    var profileFile = Arg("file", "Path to a .cadjson file.");
    var profileName = ReqOpt("--name", "Unique profile name.");
    var profilePoints = ReqOpt("--points", "Coplanar world XYZ triples: x,y,z;x,y,z;... in meters.");
    var profileOut = Opt("--out", "Optional output path.");
    var profile = new Command("profile", "Add a closed sketch profile from coplanar world points.");
    profile.Arguments.Add(profileFile);
    profile.Options.Add(profileName); profile.Options.Add(profilePoints); profile.Options.Add(profileOut); profile.Options.Add(jsonOption);
    profile.SetAction(parse => CadCliShape.Profile(parse.GetValue(profileFile)!, parse.GetValue(profileName)!, parse.GetValue(profilePoints)!, parse.GetValue(profileOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(profile);

    var smoothFile = Arg("file", "Path to a .cadjson file.");
    var smoothName = ReqOpt("--name", "Unique stored mesh entity name, including consumed operands.");
    var smoothIterations = new Option<int>("--iterations") { DefaultValueFactory = _ => 1, Description = "Taubin passes, 1-100." };
    var smoothStrength = new Option<float>("--strength") { DefaultValueFactory = _ => 0.3f, Description = "Smoothing strength, greater than 0 and at most 0.5." };
    var smoothSubdivisions = new Option<int>("--subdivisions") { Description = "Optional Loop subdivision passes, 0-3; changes mesh topology." };
    var smoothFeatureAngle = new Option<float>("--feature-angle") { Description = "Preserve creases at or above this angle in degrees; 0 disables." };
    var smoothProtect = Opt("--protect", "Comma-separated root solids to check against each affected root.");
    var smoothClearance = new Option<float>("--clearance") { Description = "Minimum measured clearance from protected solids, in meters." };
    var smoothOut = Opt("--out", "Optional output path.");
    var smooth = new Command("smooth", "Smooth or subdivide a stored mesh; check fit and self-intersections separately.");
    smooth.Arguments.Add(smoothFile);
    smooth.Options.Add(smoothName); smooth.Options.Add(smoothIterations); smooth.Options.Add(smoothStrength); smooth.Options.Add(smoothSubdivisions); smooth.Options.Add(smoothFeatureAngle); smooth.Options.Add(smoothProtect); smooth.Options.Add(smoothClearance); smooth.Options.Add(smoothOut); smooth.Options.Add(jsonOption);
    smooth.SetAction(parse => CadCliShape.Smooth(parse.GetValue(smoothFile)!, parse.GetValue(smoothName)!, parse.GetValue(smoothIterations), parse.GetValue(smoothStrength), parse.GetValue(smoothSubdivisions), parse.GetValue(smoothFeatureAngle), parse.GetValue(smoothProtect), parse.GetValue(smoothClearance), parse.GetValue(smoothOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(smooth);

    var wrapFile = Arg("file", "Path to a .cadjson file.");
    var wrapName = ReqOpt("--name", "Unique name for the envelope shell.");
    var wrapAround = ReqOpt("--around", "Comma-separated root solid names to enclose.");
    var wrapClearance = ReqNum("--clearance");
    var wrapThickness = ReqNum("--thickness");
    var wrapOut = Opt("--out", "Optional output path.");
    var wrap = new Command("wrap", "Create an axis-aligned clearance envelope shell around selected solids.");
    wrap.Arguments.Add(wrapFile);
    wrap.Options.Add(wrapName); wrap.Options.Add(wrapAround); wrap.Options.Add(wrapClearance); wrap.Options.Add(wrapThickness); wrap.Options.Add(wrapOut); wrap.Options.Add(jsonOption);
    wrap.SetAction(parse => CadCliShape.Wrap(parse.GetValue(wrapFile)!, parse.GetValue(wrapName)!, parse.GetValue(wrapAround)!, parse.GetValue(wrapClearance)!.Value, parse.GetValue(wrapThickness)!.Value, parse.GetValue(wrapOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(wrap);

    var renFile = Arg("file", "Path to a .cadjson file.");
    var ren = new Command("rename", "Rename a root solid.");
    var renName = ReqOpt("--name", "Current name.");
    var renTo = ReqOpt("--to", "New name.");
    var renOut = Opt("--out", "Optional output path.");
    ren.Arguments.Add(renFile);
    ren.Options.Add(renName);
    ren.Options.Add(renTo);
    ren.Options.Add(renOut);
    ren.Options.Add(jsonOption);
    ren.SetAction(parse => CadCliModel.Rename(parse.GetValue(renFile)!, parse.GetValue(renName)!, parse.GetValue(renTo)!, parse.GetValue(renOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(ren);

    var colFile = Arg("file", "Path to a .cadjson file.");
    var col = new Command("color", "Set a root solid color.");
    var colName = ReqOpt("--name", "Root solid name.");
    var colRgb = ReqOpt("--rgb", "r,g,b in 0-1.");
    var colOut = Opt("--out", "Optional output path.");
    col.Arguments.Add(colFile);
    col.Options.Add(colName);
    col.Options.Add(colRgb);
    col.Options.Add(colOut);
    col.Options.Add(jsonOption);
    col.SetAction(parse => CadCliModel.Color(parse.GetValue(colFile)!, parse.GetValue(colName)!, parse.GetValue(colRgb)!, parse.GetValue(colOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(col);

    var matFile = Arg("file", "Path to a .cadjson file.");
    var mat = new Command("material", "Set a root solid material name used for density.");
    var matName = ReqOpt("--name", "Root solid name.");
    var matValue = ReqOpt("--value", "Material name such as steel, aluminum, or oak.");
    var matOut = Opt("--out", "Optional output path.");
    mat.Arguments.Add(matFile);
    mat.Options.Add(matName);
    mat.Options.Add(matValue);
    mat.Options.Add(matOut);
    mat.Options.Add(jsonOption);
    mat.SetAction(parse => CadCliModel.Material(parse.GetValue(matFile)!, parse.GetValue(matName)!, parse.GetValue(matValue)!, parse.GetValue(matOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(mat);

    var paintFile = Arg("file", "Path to a .cadjson file.");
    var paint = new Command("paint", "Paint a root solid or one named face.");
    var paintName = ReqOpt("--name", "Root solid name.");
    var paintValue = ReqOpt("--value", "Coating name such as Industrial-yellow or Cabin-white.");
    var paintFace = Opt("--face", "Optional face name such as top, bottom, front, or back.");
    var paintOut = Opt("--out", "Optional output path.");
    paint.Arguments.Add(paintFile);
    paint.Options.Add(paintName);
    paint.Options.Add(paintValue);
    paint.Options.Add(paintFace);
    paint.Options.Add(paintOut);
    paint.Options.Add(jsonOption);
    paint.SetAction(parse => CadCliModel.Paint(parse.GetValue(paintFile)!, parse.GetValue(paintName)!, parse.GetValue(paintValue)!, parse.GetValue(paintFace), parse.GetValue(paintOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(paint);

    var decalFile = Arg("file", "Path to a .cadjson file.");
    var decal = new Command("decal", "Place a layered face decal.");
    var decalName = ReqOpt("--name", "Root solid name.");
    var decalFace = ReqOpt("--face", "Face name.");
    var decalArt = ReqOpt("--artwork", "Built-in artwork or image path.");
    var decalU = ReqOpt("--u", "Unrotated lower-left U in face metres.");
    var decalV = ReqOpt("--v", "Unrotated lower-left V in face metres.");
    var decalW = ReqOpt("--width", "Decal width in metres.");
    var decalH = ReqOpt("--height", "Decal height in metres.");
    var decalOrder = Opt("--order", "Draw level. Default 0. Same level cannot overlap.");
    var decalOut = Opt("--out", "Optional output path.");
    decal.Arguments.Add(decalFile);
    decal.Options.Add(decalName);
    decal.Options.Add(decalFace);
    decal.Options.Add(decalArt);
    decal.Options.Add(decalU);
    decal.Options.Add(decalV);
    decal.Options.Add(decalW);
    decal.Options.Add(decalH);
    decal.Options.Add(decalOrder);
    decal.Options.Add(decalOut);
    decal.Options.Add(jsonOption);
    decal.SetAction(parse => CadCliModel.Decal(
        parse.GetValue(decalFile)!,
        parse.GetValue(decalName)!,
        parse.GetValue(decalFace)!,
        parse.GetValue(decalArt)!,
        float.Parse(parse.GetValue(decalU)!, CultureInfo.InvariantCulture),
        float.Parse(parse.GetValue(decalV)!, CultureInfo.InvariantCulture),
        float.Parse(parse.GetValue(decalW)!, CultureInfo.InvariantCulture),
        float.Parse(parse.GetValue(decalH)!, CultureInfo.InvariantCulture),
        int.TryParse(parse.GetValue(decalOrder), NumberStyles.Integer, CultureInfo.InvariantCulture, out var order) ? order : 0,
        parse.GetValue(decalOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(decal);

    var looksFile = Arg("file", "Path to a .cadjson file.");
    var looks = new Command("looks", "Report material, coating, and ordered face decals.");
    var looksName = ReqOpt("--name", "Root solid name.");
    looks.Arguments.Add(looksFile);
    looks.Options.Add(looksName);
    looks.Options.Add(jsonOption);
    looks.SetAction(parse => CadCliModel.Looks(parse.GetValue(looksFile)!, parse.GetValue(looksName)!, parse.GetValue(jsonOption)));
    root.Subcommands.Add(looks);

    var tagFile = Arg("file", "Path to a .cadjson file.");
    var tagName = Opt("--name", "Exact entity name.");
    var tagContains = Opt("--contains", "Name substring.");
    var tagKind = Opt("--kind", "Entity kind filter.");
    var tagProperty = Opt("--property", "properties key, for example fabPartId or role.");
    var tagValue = Opt("--value", "Optional properties value for --property.");
    var tagRelated = new Option<bool>("--related") { Description = "Include descendants linked by parentId or physicalRelationship." };
    var tagAdd = Opt("--add", "Comma-separated tags to add.");
    var tagSpace = Opt("--space", "Space name to assign, for example BRIDGE.");
    var tagOut = Opt("--out", "Optional output path.");
    var tag = new Command("tag", "Add tags and optional space membership to a working set.");
    tag.Arguments.Add(tagFile);
    tag.Options.Add(tagName);
    tag.Options.Add(tagContains);
    tag.Options.Add(tagKind);
    tag.Options.Add(tagProperty);
    tag.Options.Add(tagValue);
    tag.Options.Add(tagRelated);
    tag.Options.Add(tagAdd);
    tag.Options.Add(tagSpace);
    tag.Options.Add(tagOut);
    tag.Options.Add(jsonOption);
    tag.SetAction(parse => CadCliModel.Tag(
        parse.GetValue(tagFile)!,
        parse.GetValue(tagName),
        parse.GetValue(tagContains),
        parse.GetValue(tagKind),
        parse.GetValue(tagProperty),
        parse.GetValue(tagValue),
        parse.GetValue(tagRelated),
        parse.GetValue(tagAdd),
        parse.GetValue(tagSpace),
        parse.GetValue(tagOut),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(tag);

    var delFile = Arg("file", "Path to a .cadjson file.");
    var del = new Command("delete", "Remove a root solid.");
    var delName = ReqOpt("--name", "Root solid name.");
    var delOut = Opt("--out", "Optional output path.");
    del.Arguments.Add(delFile);
    del.Options.Add(delName);
    del.Options.Add(delOut);
    del.Options.Add(jsonOption);
    del.SetAction(parse => CadCliModel.Delete(parse.GetValue(delFile)!, parse.GetValue(delName)!, parse.GetValue(delOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(del);

    var applyFile = Arg("file", "Existing or new .cadjson path.");
    var applyOps = ReqOpt("--ops", "JSON array of modeling operations.");
    var applyOut = Opt("--out", "Optional output path.");
    var apply = new Command("apply", "Run a JSON array of modeling operations.");
    apply.Arguments.Add(applyFile);
    apply.Options.Add(applyOps);
    apply.Options.Add(applyOut);
    apply.Options.Add(jsonOption);
    apply.SetAction(parse => CadCliApply.Apply(parse.GetValue(applyFile)!, parse.GetValue(applyOps)!, parse.GetValue(applyOut), parse.GetValue(jsonOption)));
    root.Subcommands.Add(apply);
}

static void AddBoolean(RootCommand root, Option<bool> jsonOption, string verb, string description, CadBooleanOp op)
{
    var file = Arg("file", "Path to a .cadjson file.");
    var name = ReqOpt("--name", "Target solid.");
    var with = ReqOpt("--with", "Other solid.");
    var output = Opt("--out", "Optional output path.");
    var command = new Command(verb, description);
    command.Arguments.Add(file);
    command.Options.Add(name);
    command.Options.Add(with);
    command.Options.Add(output);
    command.Options.Add(jsonOption);
    command.SetAction(parse => CadCliModel.Boolean(
        parse.GetValue(file)!,
        parse.GetValue(name)!,
        parse.GetValue(with)!,
        op,
        parse.GetValue(output),
        parse.GetValue(jsonOption)));
    root.Subcommands.Add(command);
}

static void AddExport(RootCommand root, Option<bool> jsonOption)
{
    var exportPath = Arg("path", "Path to a .cadjson file.");
    var export = new Command("export", "Export scene, phys, STL, OBJ, STEP, DXF, BOM, PNG, SVG, and/or a contact sheet.");
    var exportScene = Opt("--scene", "Output .nov3djson path.");
    var exportPhys = Opt("--phys", "Output .cadphys.json path.");
    var exportStl = Opt("--stl", "Output STL path.");
    var exportObj = Opt("--obj", "Output Wavefront OBJ path.");
    var exportStep = Opt("--step", "Output tessellated STEP path.");
    var exportDxf = Opt("--dxf", "Output DXF path.");
    var exportBom = Opt("--bom", "Output BOM .json or .csv path.");
    var exportPng = Opt("--png", "Output PNG preview path.");
    var exportSvg = Opt("--svg", "Output SVG preview path.");
    var exportSnapshot = Opt("--snapshot", "Output four-view PNG contact sheet.");
    var exportName = Opt("--name", "Optional solid to preview or write as STL.");
    var exportOrbit = Num("--orbit");
    var exportElev = Num("--elevation");
    var exportAim = Opt("--aim", "Camera aim x,y,z.");
    var exportDistance = Num("--distance");
    var exportSize = Opt("--size", "Preview size WIDTHxHEIGHT.");
    export.Arguments.Add(exportPath);
    export.Options.Add(exportScene);
    export.Options.Add(exportPhys);
    export.Options.Add(exportStl);
    export.Options.Add(exportObj);
    export.Options.Add(exportStep);
    export.Options.Add(exportDxf);
    export.Options.Add(exportBom);
    export.Options.Add(exportPng);
    export.Options.Add(exportSvg);
    export.Options.Add(exportSnapshot);
    export.Options.Add(exportName);
    export.Options.Add(exportOrbit);
    export.Options.Add(exportElev);
    export.Options.Add(exportAim);
    export.Options.Add(exportDistance);
    export.Options.Add(exportSize);
    var exportClass = AddClassificationOptions(export);
    export.Options.Add(jsonOption);
    export.SetAction(parse => CadCliApp.Export(
        parse.GetValue(exportPath)!,
        parse.GetValue(exportScene),
        parse.GetValue(exportPhys),
        parse.GetValue(exportStl),
        parse.GetValue(exportPng),
        parse.GetValue(exportSvg),
        parse.GetValue(exportSnapshot),
        parse.GetValue(exportName),
        parse.GetValue(exportOrbit),
        parse.GetValue(exportElev),
        parse.GetValue(exportAim),
        parse.GetValue(exportDistance),
        parse.GetValue(exportSize),
        parse.GetValue(jsonOption),
        parse.GetValue(exportClass.Spaces),
        parse.GetValue(exportClass.Layers),
        parse.GetValue(exportClass.Tags),
        parse.GetValue(exportClass.ExcludeSpaces),
        parse.GetValue(exportClass.ExcludeLayers),
        parse.GetValue(exportClass.ExcludeTags),
        parse.GetValue(exportClass.AllTags),
        parse.GetValue(exportObj),
        parse.GetValue(exportStep),
        parse.GetValue(exportDxf),
        parse.GetValue(exportBom)));
    root.Subcommands.Add(export);

    var drawPath = Arg("path", "Path to a .cadjson file.");
    var drawOut = ReqOpt("--out", "Output SVG path.");
    var drawViews = Opt("--views", "Comma-separated views: front,back,left,right,top,bottom.");
    var drawTitle = Opt("--title", "Drawing title.");
    var drawName = Opt("--name", "Optional solid to draw.");
    var draw = new Command("draw", "Write an orthographic technical drawing SVG.");
    draw.Arguments.Add(drawPath);
    draw.Options.Add(drawOut);
    draw.Options.Add(drawViews);
    draw.Options.Add(drawTitle);
    draw.Options.Add(drawName);
    var drawClass = AddClassificationOptions(draw);
    draw.Options.Add(jsonOption);
    draw.SetAction(parse => CadCliDraw.Draw(
        parse.GetValue(drawPath)!,
        parse.GetValue(drawOut)!,
        parse.GetValue(drawViews),
        parse.GetValue(drawTitle),
        parse.GetValue(drawName),
        parse.GetValue(jsonOption),
        CadCliHost.Classification(
            parse.GetValue(drawClass.Spaces),
            parse.GetValue(drawClass.Layers),
            parse.GetValue(drawClass.Tags),
            parse.GetValue(drawClass.ExcludeSpaces),
            parse.GetValue(drawClass.ExcludeLayers),
            parse.GetValue(drawClass.ExcludeTags),
            parse.GetValue(drawClass.AllTags))));
    root.Subcommands.Add(draw);

    var bpPath = Arg("path", "Path to a .cadjson file.");
    var bpOut = ReqOpt("--out-dir", "Blueprint output directory.");
    var bpContext = Opt("--context", "Blueprint context, for example house or spaceship.");
    var blueprint = new Command("blueprint", "Export CadBlueprint JSON, HTML, SVG, and PDF sheets.");
    blueprint.Arguments.Add(bpPath);
    blueprint.Options.Add(bpOut);
    blueprint.Options.Add(bpContext);
    var blueprintClass = AddClassificationOptions(blueprint);
    blueprint.Options.Add(jsonOption);
    blueprint.SetAction(parse => CadCliBlueprint.Export(
        parse.GetValue(bpPath)!,
        parse.GetValue(bpOut)!,
        parse.GetValue(bpContext),
        parse.GetValue(jsonOption),
        CadCliHost.Classification(
            parse.GetValue(blueprintClass.Spaces),
            parse.GetValue(blueprintClass.Layers),
            parse.GetValue(blueprintClass.Tags),
            parse.GetValue(blueprintClass.ExcludeSpaces),
            parse.GetValue(blueprintClass.ExcludeLayers),
            parse.GetValue(blueprintClass.ExcludeTags),
            parse.GetValue(blueprintClass.AllTags))));
    root.Subcommands.Add(blueprint);

    var renderPath = Arg("path", "Path to a .cadjson file.");
    var renderOut = ReqOpt("--out-dir", "Output directory for stills.");
    var renderPreset = Opt("--preset", "Still size: preview, interactive, standard, cinematic, or hero.");
    var renderEngine = Opt("--engine", "raylib (default), cycles, or software.");
    var renderViews = Opt("--views", "Comma-separated camera names, or all. Default stills: iso,front,top when no sibling cameras exist.");
    var renderName = Opt("--name", "Optional solid to render.");
    var renderCameras = Opt("--cameras", "JSON file of named still cameras. Default: <model-name>.cameras.json beside the document.");
    var renderGroup = Opt("--group", "Sibling camera group to render.");
    var renderAmbient = Opt("--ambient", "Raylib ambient volumes and optional inspection lights.");
    var renderVideo = Opt("--video", "Optional Raylib movie: orbit, flyby, or walk.");
    var renderSeconds = new Option<double>("--seconds") { Description = "Movie length in seconds. Default 2.", DefaultValueFactory = _ => 2 };
    var renderFps = new Option<int>("--fps") { Description = "Movie frames per second. Default 24.", DefaultValueFactory = _ => 24 };
    var render = new Command("render", "Emit Raylib, Cycles, or software stills from remaining CAD roots.");
    render.Arguments.Add(renderPath);
    render.Options.Add(renderOut);
    render.Options.Add(renderPreset);
    render.Options.Add(renderEngine);
    render.Options.Add(renderViews);
    render.Options.Add(renderName);
    render.Options.Add(renderCameras);
    render.Options.Add(renderGroup);
    var renderPositions = Opt("--position", "Preview instance=percent assignments without saving.");
    render.Options.Add(renderPositions);
    render.Options.Add(renderAmbient);
    render.Options.Add(renderVideo);
    render.Options.Add(renderSeconds);
    render.Options.Add(renderFps);
    var renderClass = AddClassificationOptions(render);
    render.Options.Add(jsonOption);
    render.SetAction(parse => CadCliRender.Render(
        parse.GetValue(renderPath)!,
        parse.GetValue(renderOut)!,
        parse.GetValue(renderPreset),
        parse.GetValue(renderEngine),
        parse.GetValue(renderViews),
        parse.GetValue(renderName),
        parse.GetValue(jsonOption),
        CadCliHost.Classification(
            parse.GetValue(renderClass.Spaces),
            parse.GetValue(renderClass.Layers),
            parse.GetValue(renderClass.Tags),
            parse.GetValue(renderClass.ExcludeSpaces),
            parse.GetValue(renderClass.ExcludeLayers),
            parse.GetValue(renderClass.ExcludeTags),
            parse.GetValue(renderClass.AllTags)),
        parse.GetValue(renderCameras),
        parse.GetValue(renderAmbient),
        parse.GetValue(renderVideo),
        parse.GetValue(renderSeconds),
        parse.GetValue(renderFps), parse.GetValue(renderPositions),
        parse.GetValue(renderGroup)));
    root.Subcommands.Add(render);
}

static void AddRun(RootCommand root)
{
    var run = new Command("run", "Run a C# file-based CAD script whose Build path writes --out.");
    var scriptArg = Arg("script", "Path to a .cs file-based app.");
    var runOut = ReqOpt("--out", "Output .cadjson path.");
    var runStl = Opt("--stl", "Optional STL path.");
    var runScene = Opt("--scene", "Optional .nov3djson path.");
    var runPhys = Opt("--phys", "Optional .cadphys.json path.");
    var runPng = Opt("--png", "Optional PNG preview path.");
    var runSvg = Opt("--svg", "Optional SVG preview path.");
    var runSnapshot = Opt("--snapshot", "Optional four-view PNG contact sheet.");
    run.Arguments.Add(scriptArg);
    run.Options.Add(runOut);
    run.Options.Add(runStl);
    run.Options.Add(runScene);
    run.Options.Add(runPhys);
    run.Options.Add(runPng);
    run.Options.Add(runSvg);
    run.Options.Add(runSnapshot);
    run.SetAction(parse => CadCliApp.Run(
        parse.GetValue(scriptArg)!,
        parse.GetValue(runOut)!,
        parse.GetValue(runStl),
        parse.GetValue(runScene),
        parse.GetValue(runPhys),
        parse.GetValue(runPng),
        parse.GetValue(runSvg),
        parse.GetValue(runSnapshot)));
    root.Subcommands.Add(run);
}

static ClassificationOptions AddClassificationOptions(Command command)
{
    var spaces = Opt("--space", "Comma-separated space names to include.");
    var layers = Opt("--layer", "Comma-separated layer names to include.");
    var tags = Opt("--tag", "Comma-separated tags to include.");
    var excludeSpaces = Opt("--exclude-space", "Comma-separated space names to exclude.");
    var excludeLayers = Opt("--exclude-layer", "Comma-separated layer names to exclude.");
    var excludeTags = Opt("--exclude-tag", "Comma-separated tags to exclude.");
    var allTags = new Option<bool>("--all-tags") { Description = "Require every included tag." };
    command.Options.Add(spaces);
    command.Options.Add(layers);
    command.Options.Add(tags);
    command.Options.Add(excludeSpaces);
    command.Options.Add(excludeLayers);
    command.Options.Add(excludeTags);
    command.Options.Add(allTags);
    return new ClassificationOptions(spaces, layers, tags, excludeSpaces, excludeLayers, excludeTags, allTags);
}

static Command Cmd(string name, string description, Option<bool> jsonOption, Func<ParseResult, int> action)
{
    var command = new Command(name, description);
    command.Options.Add(jsonOption);
    command.SetAction(action);
    return command;
}

static Argument<string> Arg(string name, string description) => new(name) { Description = description };

static Option<string?> Opt(string name, string description) => new(name) { Description = description };

static Option<string> ReqOpt(string name, string description) => new(name) { Description = description, Required = true };

static Option<float?> Num(string name) => new(name);

static Option<float?> ReqNum(string name) => new(name) { Required = true };

internal sealed record ClassificationOptions(
    Option<string?> Spaces,
    Option<string?> Layers,
    Option<string?> Tags,
    Option<string?> ExcludeSpaces,
    Option<string?> ExcludeLayers,
    Option<string?> ExcludeTags,
    Option<bool> AllTags);
