using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.TypeSystem;

var path = Path.Combine(
	Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
	@".nuget\packages\engramacorestandar\1.1.2\lib\netstandard2.1\EngramaCoreStandar.dll");

var decompiler = new CSharpDecompiler(path, new DecompilerSettings());
var module = decompiler.TypeSystem.MainModule;
foreach (var type in module.TypeDefinitions.Where(t => t.Name.Contains("Dapper") || t.Name.Contains("SpRequest") || t.Name.Contains("Helper")))
{
	Console.WriteLine(type.FullName);
}

foreach (var name in new[]
{
	"EngramaCoreStandar.Dapper.DapperMangerHelper",
	"EngramaCoreStandar.Dapper.Interfaces.IDapperManagerHelper"
})
{
	try
	{
		Console.WriteLine("==== " + name + " ====");
		Console.WriteLine(decompiler.DecompileTypeAsString(new FullTypeName(name)));
	}
	catch (Exception ex)
	{
		Console.WriteLine(name + ": " + ex.Message);
	}
}
