---
title: 샘플 문서
author: MD Viewer
---

# MD Viewer 샘플 문서

이 문서는 **MD Viewer** 의 렌더링 기능을 확인하기 위한 샘플입니다. *기울임*, ~~취소선~~, `인라인 코드`, ==형광펜==, <kbd>Ctrl</kbd>+<kbd>O</kbd> :smile:

## 목록

- 순서 없는 목록
  - 중첩 항목
- [x] 완료한 작업
- [ ] 남은 작업

1. 첫째
2. 둘째

## 표

| 기능 | 지원 | 비고 |
|:-----|:----:|-----:|
| GFM 표 | ✅ | 정렬 지원 |
| 작업 목록 | ✅ | 읽기 전용 |
| 코드 강조 | ✅ | highlight.js |
| 자동 새로 고침 | ✅ | 파일 저장 시 |

## 코드

```csharp
public static string Hello(string name)
{
    // 주석
    return $"안녕하세요, {name}!";
}
```

```python
def fib(n: int) -> int:
    return n if n < 2 else fib(n - 1) + fib(n - 2)
```

## 알림 블록

> [!NOTE]
> 참고 정보입니다.

> [!WARNING]
> 주의가 필요한 내용입니다.

> 일반 인용문입니다.

## 이미지와 링크

![로고](images/logo.svg)

- [다른 문서로 이동](other.md)
- [다른 문서의 특정 제목](other.md#두-번째-제목)
- [이 문서의 표 섹션](#표)
- [외부 링크](https://github.com/tgkim-project/md-viewer)

## 각주

각주 예시입니다.[^1]

[^1]: 각주 내용입니다.

### 정의 목록

용어
:   용어에 대한 설명입니다.
