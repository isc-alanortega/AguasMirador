using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.TestModule;
using AguasMirador.Share.Objects.TestModule;

namespace AguasMirador.API.EngramaLevels.Domain.Interfaces
{
	public interface ITestDomain
	{
		Task<Response<IEnumerable<Test_Table>>> GetTestTableDataType(DtoGetTestTableDataType PostModel);
		Task<Response<Test_Table>> SaveTest_Table(DtoaveTest_Table PostModel);
		Task<Response<IEnumerable<Test_Table>>> TestTable(DtoTestTable DAOmodel);
	}
}
