using System;
using System.Collections.Generic;

/// <summary>
/// 스테이지 실행 컨텍스트에서 사용할 기능 서비스를 타입별로 보관합니다.
/// </summary>
public class StageExecutionServiceRegistry
{
    /// <summary>
    /// 서비스 타입과 구현 인스턴스를 연결하는 저장소입니다.
    /// </summary>
    private readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

    /// <summary>
    /// 기능 서비스를 지정 타입으로 등록합니다.
    /// </summary>
    public void Register<T>(T service) where T : class
    {
        if (service == null)
            return;

        services[typeof(T)] = service;
    }

    /// <summary>
    /// 지정 타입의 기능 서비스를 반환합니다.
    /// </summary>
    public T Get<T>() where T : class
    {
        return services.TryGetValue(typeof(T), out object service) ? service as T : null;
    }
}
