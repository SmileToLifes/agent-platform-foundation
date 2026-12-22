using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Routing;

namespace BuildingBlocks.AspNetCore.Routing;

/// <summary>在生成路由时替换业务控制器的写方法，保持路径和参数绑定不变。</summary>
internal sealed class GetPostConvention : IApplicationModelConvention
{
    /// <summary>按宿主配置转换控制器写操作的方法并保留原始方法信息。</summary>
    /// <param name="application">待调整的控制器应用模型。</param>
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            if (!typeof(ApiControllerBase).IsAssignableFrom(controller.ControllerType)) continue;
            foreach (var selector in controller.Actions.SelectMany(action => action.Selectors))
            {
                var constraint = selector.ActionConstraints.OfType<HttpMethodActionConstraint>().SingleOrDefault();
                if (constraint is null || constraint.HttpMethods.Count() != 1)
                    throw new InvalidOperationException("受限模式要求每条业务路由显式声明一种 HTTP 方法。");
                var method = constraint.HttpMethods.Single();
                if (method == "GET") continue;
                if (method is not ("POST" or "PUT" or "PATCH" or "DELETE"))
                    throw new InvalidOperationException($"受限模式不支持业务方法 {method}。");

                selector.EndpointMetadata.Add(new OriginalHttpMethod { Method = method });
                if (method == "POST") continue;
                selector.ActionConstraints.Remove(constraint);
                selector.ActionConstraints.Add(new HttpMethodActionConstraint(["POST"]));
                // 同步更新路由匹配器和 MVC 使用的元数据，禁止原方法继续命中。
                foreach (var metadata in selector.EndpointMetadata.OfType<IHttpMethodMetadata>().ToArray())
                    selector.EndpointMetadata.Remove(metadata);
                selector.EndpointMetadata.Add(new HttpMethodMetadata(["POST"]));
            }
        }
    }
}
