using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.SharedKernel.Tests;

[TestClass]
public class ResultTests
{
    [TestMethod]
    public void SuccessResult_SetsSuccessWithoutError()
    {
        var result = Result.Success();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.IsFailure);
        Assert.AreEqual(Error.None, result.Error);
    }

    [TestMethod]
    public void FailureResult_SetsFailureWithError()
    {
        var error = new Error("foundation.invalid", "Validation failed.");

        var result = Result.Failure(error);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual(error, result.Error);
    }

    [TestMethod]
    public void GenericSuccessResult_ReturnsValue()
    {
        var result = Result<int>.Success(42);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(42, result.Value);
    }
}
