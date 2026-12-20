; Assembly listing for method Hot:Identity(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; fully interruptible
; No PGO data
; 0 inlinees with PGO data; 3 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 32

G_M000_IG02:                ;; offset=0x0005
       xor      eax, eax
       xor      r8d, r8d
       test     edx, edx
       jle      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x000E
       mov      rcx, gword ptr [rcx+0x18]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0012
       mov      r10, rcx
       movzx    r9, r8b
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG06
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      rax, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      rax, r9
       sar      r10, 4
       add      rax, r10
       inc      r8d
       cmp      r8d, edx
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0065
       add      rsp, 32
       pop      rbx
       ret

G_M000_IG06:                ;; offset=0x006B
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 113

; Assembly listing for method Hot:Copy(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; fully interruptible
; No PGO data
; 0 inlinees with PGO data; 7 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 32

G_M000_IG02:                ;; offset=0x0005
       xor      eax, eax
       xor      r8d, r8d
       test     edx, edx
       jle      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x000E
       mov      rcx, gword ptr [rcx+0x20]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0012
       mov      r10, rcx
       movzx    r9, r8b
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG06
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      rax, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      rax, r9
       sar      r10, 4
       add      rax, r10
       inc      r8d
       cmp      r8d, edx
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0065
       add      rsp, 32
       pop      rbx
       ret

G_M000_IG06:                ;; offset=0x006B
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 113

; Assembly listing for method Hot:Shared(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; fully interruptible
; No PGO data
; 0 inlinees with PGO data; 8 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 32

G_M000_IG02:                ;; offset=0x0005
       xor      eax, eax
       xor      r8d, r8d
       test     edx, edx
       jle      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x000E
       mov      rcx, gword ptr [rcx+0x20]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0012
       mov      r10, rcx
       movzx    r9, r8b
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG06
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      rax, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      rax, r9
       sar      r10, 4
       add      rax, r10
       inc      r8d
       cmp      r8d, edx
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0065
       add      rsp, 32
       pop      rbx
       ret

G_M000_IG06:                ;; offset=0x006B
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 113

; Assembly listing for method Hot:StaticCalls(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; fully interruptible
; No PGO data
; 0 inlinees with PGO data; 4 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 32

G_M000_IG02:                ;; offset=0x0005
       xor      eax, eax
       xor      r8d, r8d
       test     edx, edx
       jle      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x000E
       mov      rcx, gword ptr [rcx+0x28]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0012
       mov      r10, rcx
       movzx    r9, r8b
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG06
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      rax, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      rax, r9
       sar      r10, 4
       add      rax, r10
       inc      r8d
       cmp      r8d, edx
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0065
       add      rsp, 32
       pop      rbx
       ret

G_M000_IG06:                ;; offset=0x006B
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 113

; Assembly listing for method Driver:Scan(Scene,System.Func`3[Scene,int,ulong],int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; partially interruptible
; No PGO data

G_M000_IG01:                ;; offset=0x0000
       push     r14
       push     rdi
       push     rsi
       push     rbp
       push     rbx
       sub      rsp, 32
       mov      rbx, rcx
       mov      rsi, rdx
       mov      edi, r8d

G_M000_IG02:                ;; offset=0x0013
       xor      ebp, ebp
       xor      r14d, r14d
       test     edi, edi
       jle      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x001C
       mov      r8, gword ptr [rbx+0x48]
       cmp      r14d, dword ptr [r8+0x08]
       jae      SHORT G_M000_IG06
       mov      r8d, dword ptr [r8+4*r14+0x10]
       mov      rdx, rbx
       mov      rcx, gword ptr [rsi+0x10]
       call     [rsi+0x18]System.Func`3[System.__Canon,int,ulong]:Invoke(System.__Canon,int):ulong:this
       add      rbp, rax
       inc      r14d
       cmp      r14d, edi
       jl       SHORT G_M000_IG03

G_M000_IG04:                ;; offset=0x0040
       mov      rax, rbp

G_M000_IG05:                ;; offset=0x0043
       add      rsp, 32
       pop      rbx
       pop      rbp
       pop      rsi
       pop      rdi
       pop      r14
       ret

G_M000_IG06:                ;; offset=0x004E
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 84

; Assembly listing for method Hot:Native(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; partially interruptible
; No PGO data
; 0 inlinees with PGO data; 1 single block inlinees; 1 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 96

G_M000_IG02:                ;; offset=0x0005
       mov      r8, gword ptr [rcx+0x10]
       mov      rcx, gword ptr [rcx+0x18]
       cmp      edx, dword ptr [rcx+0x08]
       jae      G_M000_IG05
       mov      edx, edx
       lea      rdx, [rdx+2*rdx]
       vmovdqu  xmm0, xmmword ptr [rcx+8*rdx+0x10]
       vmovdqu  xmmword ptr [rsp+0x38], xmm0
       mov      rax, qword ptr [rcx+8*rdx+0x20]
       mov      qword ptr [rsp+0x48], rax
       mov      rcx, r8
       lea      r8, [rsp+0x38]
       lea      rdx, [rsp+0x50]
       cmp      dword ptr [rcx], ecx
       call     [Spatial.Next.OccupancyView:Mask(Spatial.Next.GridPoint):System.ValueTuple`2[ulong,ulong]:this]
       mov      rcx, qword ptr [rsp+0x50]
       mov      rax, qword ptr [rsp+0x58]
       test     rcx, rax
       jne      SHORT G_M000_IG04
       mov      qword ptr [rsp+0x28], rcx
       mov      qword ptr [rsp+0x30], rax
       lea      rcx, [rsp+0x28]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x006C
       add      rsp, 96
       pop      rbx
       ret

G_M000_IG04:                ;; offset=0x0072
       mov      rcx, 0x7FF9E899AF38
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x1A140FF6460
       call     [System.ArgumentException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG05:                ;; offset=0x00A0
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 166

; Assembly listing for method Hot:Rebuild(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; partially interruptible
; No PGO data
; 0 inlinees with PGO data; 5 single block inlinees; 1 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 96

G_M000_IG02:                ;; offset=0x0005
       mov      r8, gword ptr [rcx+0x20]
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG05
       mov      edx, edx
       lea      rdx, [rdx+2*rdx]
       lea      r8, bword ptr [r8+8*rdx+0x10]
       mov      rdx, qword ptr [r8]
       mov      rax, qword ptr [r8+0x08]
       mov      r8, qword ptr [r8+0x10]
       mov      rcx, gword ptr [rcx+0x10]
       mov      qword ptr [rsp+0x38], rdx
       mov      qword ptr [rsp+0x40], rax
       mov      qword ptr [rsp+0x48], r8
       lea      r8, [rsp+0x38]
       lea      rdx, [rsp+0x50]
       cmp      dword ptr [rcx], ecx
       call     [Spatial.Next.OccupancyView:Mask(Spatial.Next.GridPoint):System.ValueTuple`2[ulong,ulong]:this]
       mov      rcx, qword ptr [rsp+0x50]
       mov      rax, qword ptr [rsp+0x58]
       test     rcx, rax
       jne      SHORT G_M000_IG04
       mov      qword ptr [rsp+0x28], rcx
       mov      qword ptr [rsp+0x30], rax
       lea      rcx, [rsp+0x28]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x0073
       add      rsp, 96
       pop      rbx
       ret

G_M000_IG04:                ;; offset=0x0079
       mov      rcx, 0x7FF9E899AF38
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x1A140FF6460
       call     [System.ArgumentException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG05:                ;; offset=0x00A7
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 173

; Assembly listing for method Hot:Checked(Scene,int):ulong (FullOpts)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; FullOpts code
; optimized code
; rsp based frame
; partially interruptible
; No PGO data
; 0 inlinees with PGO data; 2 single block inlinees; 1 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 112

G_M000_IG02:                ;; offset=0x0005
       mov      rbx, gword ptr [rcx+0x10]
       mov      rcx, gword ptr [rcx+0x28]
       cmp      edx, dword ptr [rcx+0x08]
       jae      G_M000_IG05
       mov      edx, edx
       lea      rdx, [rdx+2*rdx]
       vmovdqu  xmm0, xmmword ptr [rcx+8*rdx+0x10]
       vmovdqu  xmmword ptr [rsp+0x30], xmm0
       mov      rax, qword ptr [rcx+8*rdx+0x20]
       mov      qword ptr [rsp+0x40], rax
       lea      rdx, [rsp+0x30]
       lea      rcx, [rsp+0x58]
       call     [NextPort:Convert(Boundary.P3):Spatial.Next.GridPoint]
       lea      r8, [rsp+0x58]
       lea      rdx, [rsp+0x48]
       mov      rcx, rbx
       cmp      dword ptr [rcx], ecx
       call     [Spatial.Next.OccupancyView:Mask(Spatial.Next.GridPoint):System.ValueTuple`2[ulong,ulong]:this]
       mov      rcx, qword ptr [rsp+0x48]
       mov      rax, qword ptr [rsp+0x50]
       test     rcx, rax
       jne      SHORT G_M000_IG04
       mov      qword ptr [rsp+0x20], rcx
       mov      qword ptr [rsp+0x28], rax
       lea      rcx, [rsp+0x20]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x007C
       add      rsp, 112
       pop      rbx
       ret

G_M000_IG04:                ;; offset=0x0082
       mov      rcx, 0x7FF9E899AF38
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x1A140FF6460
       call     [System.ArgumentException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG05:                ;; offset=0x00B0
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 182
