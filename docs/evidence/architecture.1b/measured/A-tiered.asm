; Assembly listing for method Hot:Identity(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 160
       lea      rbp, [rsp+0xA0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0026
       mov      dword ptr [rbp-0x74], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      G_M000_IG04

G_M000_IG03:                ;; offset=0x003D
       mov      rcx, 0x7FF9E8C44A10
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x18]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [Spatial.Next.GridPoint:get_X():long:this]
       sar      rax, 4
       imul     rax, rax, 31
       mov      qword ptr [rbp-0x68], rax
       lea      rcx, [rbp-0x60]
       call     [Spatial.Next.GridPoint:get_Y():long:this]
       sar      rax, 4
       imul     rax, rax, 7
       add      rax, qword ptr [rbp-0x68]
       mov      qword ptr [rbp-0x70], rax
       lea      rcx, [rbp-0x60]
       call     [Spatial.Next.GridPoint:get_Z():long:this]
       sar      rax, 4
       mov      rcx, qword ptr [rbp-0x40]
       add      rcx, qword ptr [rbp-0x70]
       add      rax, rcx
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x00D7
       mov      eax, dword ptr [rbp-0x74]
       dec      eax
       mov      dword ptr [rbp-0x74], eax
       cmp      dword ptr [rbp-0x74], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x00E5
       lea      rcx, [rbp-0x74]
       mov      edx, 69
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x00F5
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44A14
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x0114
       add      rsp, 160
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x011D
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 291

; Assembly listing for method Hot:Identity(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x45
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 1
; 0 inlinees with PGO data; 3 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xC8], rbx
       mov      rcx, gword ptr [rsp+0xE0]
       mov      eax, dword ptr [rsp+0xE8]
       mov      r8, qword ptr [rsp+0x90]
       mov      edx, dword ptr [rsp+0x8C]

G_M000_IG02:                ;; offset=0x002B
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x002F
       mov      rcx, gword ptr [rcx+0x18]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0033
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0084
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0087
       add      rsp, 200
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0091
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 151

; Assembly listing for method Hot:Copy(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 208
       lea      rbp, [rsp+0xD0]
       xor      eax, eax
       mov      qword ptr [rbp-0x78], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x70], ymm4
       vmovdqa  xmmword ptr [rbp-0x50], xmm4
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x002F
       mov      dword ptr [rbp-0x9C], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      G_M000_IG04

G_M000_IG03:                ;; offset=0x0049
       mov      rcx, 0x7FF9E8C44A48
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x20]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_X():long:this]
       mov      qword ptr [rbp-0x80], rax
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Y():long:this]
       mov      qword ptr [rbp-0x88], rax
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Z():long:this]
       mov      qword ptr [rbp-0xA8], rax
       mov      r9, qword ptr [rbp-0xA8]
       lea      rcx, [rbp-0x78]
       mov      rdx, qword ptr [rbp-0x80]
       mov      r8, qword ptr [rbp-0x88]
       call     [Spatial.Next.GridPoint:.ctor(long,long,long):this]
       lea      rcx, [rbp-0x78]
       call     [Spatial.Next.GridPoint:get_X():long:this]
       sar      rax, 4
       imul     rax, rax, 31
       mov      qword ptr [rbp-0x90], rax
       lea      rcx, [rbp-0x78]
       call     [Spatial.Next.GridPoint:get_Y():long:this]
       sar      rax, 4
       imul     rax, rax, 7
       add      rax, qword ptr [rbp-0x90]
       mov      qword ptr [rbp-0x98], rax
       lea      rcx, [rbp-0x78]
       call     [Spatial.Next.GridPoint:get_Z():long:this]
       sar      rax, 4
       mov      rcx, qword ptr [rbp-0x40]
       add      rcx, qword ptr [rbp-0x98]
       add      rax, rcx
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x013B
       mov      eax, dword ptr [rbp-0x9C]
       dec      eax
       mov      dword ptr [rbp-0x9C], eax
       cmp      dword ptr [rbp-0x9C], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x0152
       lea      rcx, [rbp-0x9C]
       mov      edx, 97
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x0165
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44A4C
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x0184
       add      rsp, 208
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x018D
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 403

; Assembly listing for method Hot:Copy(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x61
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 1
; 0 inlinees with PGO data; 7 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xF8], rbx
       mov      rcx, gword ptr [rsp+0x110]
       mov      eax, dword ptr [rsp+0x118]
       mov      r8, qword ptr [rsp+0xC0]
       mov      edx, dword ptr [rsp+0xBC]

G_M000_IG02:                ;; offset=0x002B
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x002F
       mov      rcx, gword ptr [rcx+0x20]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0033
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0084
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0087
       add      rsp, 248
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0091
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 151

; Assembly listing for method Hot:Shared(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 208
       lea      rbp, [rsp+0xD0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0026
       mov      dword ptr [rbp-0x8C], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      G_M000_IG04

G_M000_IG03:                ;; offset=0x0040
       mov      rcx, 0x7FF9E8C44A80
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x20]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_X():long:this]
       mov      qword ptr [rbp-0x68], rax
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Y():long:this]
       mov      qword ptr [rbp-0x70], rax
       vxorps   xmm0, xmm0, xmm0
       vmovdqu  xmmword ptr [rbp-0x88], xmm0
       vmovdqu  xmmword ptr [rbp-0x80], xmm0
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Z():long:this]
       mov      qword ptr [rbp-0x98], rax
       mov      r9, qword ptr [rbp-0x98]
       lea      rcx, [rbp-0x88]
       mov      rdx, qword ptr [rbp-0x68]
       mov      r8, qword ptr [rbp-0x70]
       call     [Boundary.P3:.ctor(long,long,long):this]
       vmovdqu  xmm0, xmmword ptr [rbp-0x88]
       vmovdqu32 xmmword ptr [rbp-0xB0], xmm0
       mov      rax, qword ptr [rbp-0x78]
       mov      qword ptr [rbp-0xA0], rax
       lea      rcx, [rbp-0xB0]
       call     [Boundary.Ops:RootKey(Boundary.P3):long]
       add      rax, qword ptr [rbp-0x40]
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x0116
       mov      eax, dword ptr [rbp-0x8C]
       dec      eax
       mov      dword ptr [rbp-0x8C], eax
       cmp      dword ptr [rbp-0x8C], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x012D
       lea      rcx, [rbp-0x8C]
       mov      edx, 64
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x0140
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44A84
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x015F
       add      rsp, 208
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x0168
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 366

; Assembly listing for method Hot:Shared(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x40
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 1
; 0 inlinees with PGO data; 8 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xF8], rbx
       mov      rcx, gword ptr [rsp+0x110]
       mov      eax, dword ptr [rsp+0x118]
       mov      r8, qword ptr [rsp+0xC0]
       mov      edx, dword ptr [rsp+0xBC]

G_M000_IG02:                ;; offset=0x002B
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x002F
       mov      rcx, gword ptr [rcx+0x20]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0033
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0084
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0087
       add      rsp, 248
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0091
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 151

; Assembly listing for method Hot:StaticCalls(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 128
       lea      rbp, [rsp+0x80]
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      dword ptr [rbp-0x44], eax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0020
       mov      dword ptr [rbp-0x48], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x0034
       mov      rcx, 0x7FF9E8C44AD0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x28]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [Boundary.Ops:RootKey(Boundary.P3):long]
       add      rax, qword ptr [rbp-0x40]
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x0093
       mov      eax, dword ptr [rbp-0x48]
       dec      eax
       mov      dword ptr [rbp-0x48], eax
       cmp      dword ptr [rbp-0x48], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x00A1
       lea      rcx, [rbp-0x48]
       mov      edx, 37
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x00B1
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44AD4
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x00D0
       add      rsp, 128
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x00D9
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 223

; Assembly listing for method Driver:Scan(Scene,System.Func`3[Scene,int,ulong],int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 128
       lea      rbp, [rsp+0x80]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      gword ptr [rbp+0x18], rdx
       mov      dword ptr [rbp+0x20], r8d

G_M000_IG02:                ;; offset=0x002B
       mov      dword ptr [rbp-0x54], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x003F
       mov      rcx, 0x7FF9E8C70040
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x18]
       mov      gword ptr [rbp-0x50], rax
       mov      rcx, gword ptr [rbp-0x50]
       mov      rdx, 0x7FF9E8C70048
       call     CORINFO_HELP_DELEGATEPROFILE32
       mov      rax, gword ptr [rbp-0x50]
       mov      gword ptr [rbp-0x60], rax
       mov      rax, gword ptr [rbp-0x60]
       mov      rcx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rcx+0x48]
       mov      edx, dword ptr [rbp-0x44]
       cmp      edx, dword ptr [rcx+0x08]
       jae      SHORT G_M000_IG08
       mov      r8d, edx
       lea      rcx, bword ptr [rcx+4*r8+0x10]
       mov      r8d, dword ptr [rcx]
       mov      rdx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       mov      rax, gword ptr [rbp-0x60]
       call     [rax+0x18]System.Func`3[System.__Canon,int,ulong]:Invoke(System.__Canon,int):ulong:this
       add      rax, qword ptr [rbp-0x40]
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x00AF
       mov      eax, dword ptr [rbp-0x54]
       dec      eax
       mov      dword ptr [rbp-0x54], eax
       cmp      dword ptr [rbp-0x54], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x00BD
       lea      rcx, [rbp-0x54]
       mov      edx, 29
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x00CD
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x20]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C70150
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x00EC
       add      rsp, 128
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x00F5
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 251

; Assembly listing for method Hot:Native(Scene,int):ulong (Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 96
       lea      rbp, [rsp+0x60]
       xor      eax, eax
       mov      qword ptr [rbp-0x30], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0017
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x10]
       mov      gword ptr [rbp-0x30], rax
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x18]
       mov      ecx, dword ptr [rbp+0x18]
       cmp      ecx, dword ptr [rax+0x08]
       jae      SHORT G_M000_IG04
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x28], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x18], rcx
       mov      rdx, gword ptr [rbp-0x30]
       lea      r8, [rbp-0x28]
       lea      rcx, [rbp-0x10]
       call     [Hot:Get(Spatial.Next.OccupancyView,Spatial.Next.GridPoint):Boundary.Word]
       vmovups  xmm0, xmmword ptr [rbp-0x10]
       vmovups  xmmword ptr [rbp-0x40], xmm0
       lea      rcx, [rbp-0x40]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x0076
       add      rsp, 96
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x007C
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 130

; Assembly listing for method Hot:Rebuild(Scene,int):ulong (Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 176
       lea      rbp, [rsp+0xB0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x20], ymm4
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0020
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x20]
       mov      ecx, dword ptr [rbp+0x18]
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG04
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x18], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x08], rcx
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x10]
       mov      gword ptr [rbp-0x20], rax
       lea      rcx, [rbp-0x18]
       call     [SpatialLab.GridPoint:get_X():long:this]
       mov      qword ptr [rbp-0x28], rax
       lea      rcx, [rbp-0x18]
       call     [SpatialLab.GridPoint:get_Y():long:this]
       mov      qword ptr [rbp-0x30], rax
       vxorps   xmm0, xmm0, xmm0
       vmovdqu  xmmword ptr [rbp-0x48], xmm0
       vmovdqu  xmmword ptr [rbp-0x40], xmm0
       lea      rcx, [rbp-0x18]
       call     [SpatialLab.GridPoint:get_Z():long:this]
       mov      qword ptr [rbp-0x60], rax
       mov      r9, qword ptr [rbp-0x60]
       lea      rcx, [rbp-0x48]
       mov      rdx, qword ptr [rbp-0x28]
       mov      r8, qword ptr [rbp-0x30]
       call     [Spatial.Next.GridPoint:.ctor(long,long,long):this]
       vmovdqu  xmm0, xmmword ptr [rbp-0x48]
       vmovdqu  xmmword ptr [rbp-0x78], xmm0
       mov      rax, qword ptr [rbp-0x38]
       mov      qword ptr [rbp-0x68], rax
       lea      r8, [rbp-0x78]
       lea      rcx, [rbp-0x58]
       mov      rdx, gword ptr [rbp-0x20]
       call     [Hot:Get(Spatial.Next.OccupancyView,Spatial.Next.GridPoint):Boundary.Word]
       vmovups  xmm0, xmmword ptr [rbp-0x58]
       vmovups  xmmword ptr [rbp-0x88], xmm0
       lea      rcx, [rbp-0x88]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x00E9
       add      rsp, 176
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x00F2
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 248

; Assembly listing for method Driver:Scan(Scene,System.Func`3[Scene,int,ulong],int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x1d
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 3

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 72
       mov      qword ptr [rsp+0xC8], r14
       mov      qword ptr [rsp+0xC0], rdi
       mov      qword ptr [rsp+0xB8], rsi
       mov      qword ptr [rsp+0xB0], rbx
       mov      rbx, gword ptr [rsp+0xE0]
       mov      rsi, gword ptr [rsp+0xE8]
       mov      edi, dword ptr [rsp+0xF0]
       mov      rbp, qword ptr [rsp+0x90]
       mov      r8d, dword ptr [rsp+0x8C]

G_M000_IG02:                ;; offset=0x004C
       cmp      r8d, edi
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x0051
       mov      r14d, r8d

G_M000_IG04:                ;; offset=0x0054
       mov      r8, gword ptr [rbx+0x48]
       cmp      r14d, dword ptr [r8+0x08]
       jae      SHORT G_M000_IG07
       mov      r8d, dword ptr [r8+4*r14+0x10]
       mov      rdx, rbx
       mov      rcx, gword ptr [rsi+0x10]
       call     [rsi+0x18]System.Func`3[System.__Canon,int,ulong]:Invoke(System.__Canon,int):ulong:this
       add      rbp, rax
       inc      r14d
       cmp      r14d, edi
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0078
       mov      rax, rbp

G_M000_IG06:                ;; offset=0x007B
       add      rsp, 176
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r14
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0089
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 143

; Assembly listing for method Hot:Checked(Scene,int):ulong (Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 144
       lea      rbp, [rsp+0x90]
       xor      eax, eax
       mov      qword ptr [rbp-0x08], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x001D
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x10]
       mov      gword ptr [rbp-0x08], rax
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x28]
       mov      ecx, dword ptr [rbp+0x18]
       cmp      ecx, dword ptr [rax+0x08]
       jae      SHORT G_M000_IG04
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x48], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x38], rcx
       lea      rdx, [rbp-0x48]
       lea      rcx, [rbp-0x20]
       call     [Hot:Convert(Boundary.P3):Spatial.Next.GridPoint]
       vmovdqu  xmm0, xmmword ptr [rbp-0x20]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rax, qword ptr [rbp-0x10]
       mov      qword ptr [rbp-0x50], rax
       lea      r8, [rbp-0x60]
       lea      rcx, [rbp-0x30]
       mov      rdx, gword ptr [rbp-0x08]
       call     [Hot:Get(Spatial.Next.OccupancyView,Spatial.Next.GridPoint):Boundary.Word]
       vmovups  xmm0, xmmword ptr [rbp-0x30]
       vmovups  xmmword ptr [rbp-0x70], xmm0
       lea      rcx, [rbp-0x70]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x009C
       add      rsp, 144
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x00A5
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 171

; Assembly listing for method Hot:StaticCalls(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x25
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 2
; 0 inlinees with PGO data; 4 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xA8], rbx
       mov      rcx, gword ptr [rsp+0xC0]
       mov      eax, dword ptr [rsp+0xC8]
       mov      r8, qword ptr [rsp+0x70]
       mov      edx, dword ptr [rsp+0x6C]

G_M000_IG02:                ;; offset=0x0025
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x0029
       mov      rcx, gword ptr [rcx+0x28]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x002D
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x007E
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0081
       add      rsp, 168
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x008B
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 145

; Assembly listing for method Hot:Native(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 96
       lea      rbp, [rsp+0x60]
       xor      eax, eax
       mov      qword ptr [rbp-0x30], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0017
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x10]
       mov      gword ptr [rbp-0x30], rax
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x18]
       mov      ecx, dword ptr [rbp+0x18]
       cmp      ecx, dword ptr [rax+0x08]
       jae      SHORT G_M000_IG04
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x28], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x18], rcx
       mov      rdx, gword ptr [rbp-0x30]
       lea      r8, [rbp-0x28]
       lea      rcx, [rbp-0x10]
       call     [Hot:Get(Spatial.Next.OccupancyView,Spatial.Next.GridPoint):Boundary.Word]
       vmovups  xmm0, xmmword ptr [rbp-0x10]
       vmovups  xmmword ptr [rbp-0x40], xmm0
       lea      rcx, [rbp-0x40]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x0076
       add      rsp, 96
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x007C
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 130

; Assembly listing for method Hot:Rebuild(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 176
       lea      rbp, [rsp+0xB0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x20], ymm4
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0020
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x20]
       mov      ecx, dword ptr [rbp+0x18]
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG04
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x18], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x08], rcx
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x10]
       mov      gword ptr [rbp-0x20], rax
       lea      rcx, [rbp-0x18]
       call     [SpatialLab.GridPoint:get_X():long:this]
       mov      qword ptr [rbp-0x28], rax
       lea      rcx, [rbp-0x18]
       call     [SpatialLab.GridPoint:get_Y():long:this]
       mov      qword ptr [rbp-0x30], rax
       vxorps   xmm0, xmm0, xmm0
       vmovdqu  xmmword ptr [rbp-0x48], xmm0
       vmovdqu  xmmword ptr [rbp-0x40], xmm0
       lea      rcx, [rbp-0x18]
       call     [SpatialLab.GridPoint:get_Z():long:this]
       mov      qword ptr [rbp-0x60], rax
       mov      r9, qword ptr [rbp-0x60]
       lea      rcx, [rbp-0x48]
       mov      rdx, qword ptr [rbp-0x28]
       mov      r8, qword ptr [rbp-0x30]
       call     [Spatial.Next.GridPoint:.ctor(long,long,long):this]
       vmovdqu  xmm0, xmmword ptr [rbp-0x48]
       vmovdqu  xmmword ptr [rbp-0x78], xmm0
       mov      rax, qword ptr [rbp-0x38]
       mov      qword ptr [rbp-0x68], rax
       lea      r8, [rbp-0x78]
       lea      rcx, [rbp-0x58]
       mov      rdx, gword ptr [rbp-0x20]
       call     [Hot:Get(Spatial.Next.OccupancyView,Spatial.Next.GridPoint):Boundary.Word]
       vmovups  xmm0, xmmword ptr [rbp-0x58]
       vmovups  xmmword ptr [rbp-0x88], xmm0
       lea      rcx, [rbp-0x88]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x00E9
       add      rsp, 176
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x00F2
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 248

; Assembly listing for method Hot:Checked(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 144
       lea      rbp, [rsp+0x90]
       xor      eax, eax
       mov      qword ptr [rbp-0x08], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x001D
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x10]
       mov      gword ptr [rbp-0x08], rax
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x28]
       mov      ecx, dword ptr [rbp+0x18]
       cmp      ecx, dword ptr [rax+0x08]
       jae      SHORT G_M000_IG04
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x48], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x38], rcx
       lea      rdx, [rbp-0x48]
       lea      rcx, [rbp-0x20]
       call     [Hot:Convert(Boundary.P3):Spatial.Next.GridPoint]
       vmovdqu  xmm0, xmmword ptr [rbp-0x20]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rax, qword ptr [rbp-0x10]
       mov      qword ptr [rbp-0x50], rax
       lea      r8, [rbp-0x60]
       lea      rcx, [rbp-0x30]
       mov      rdx, gword ptr [rbp-0x08]
       call     [Hot:Get(Spatial.Next.OccupancyView,Spatial.Next.GridPoint):Boundary.Word]
       vmovups  xmm0, xmmword ptr [rbp-0x30]
       vmovups  xmmword ptr [rbp-0x70], xmm0
       lea      rcx, [rbp-0x70]
       call     [Hot:Consume(Boundary.Word):ulong]
       nop

G_M000_IG03:                ;; offset=0x009C
       add      rsp, 144
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x00A5
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 171

; Assembly listing for method Driver:Scan(Scene,System.Func`3[Scene,int,ulong],int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 128
       lea      rbp, [rsp+0x80]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      gword ptr [rbp+0x18], rdx
       mov      dword ptr [rbp+0x20], r8d

G_M000_IG02:                ;; offset=0x002B
       mov      dword ptr [rbp-0x54], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x003F
       mov      rcx, 0x7FF9E8C70040
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x18]
       mov      gword ptr [rbp-0x50], rax
       mov      rcx, gword ptr [rbp-0x50]
       mov      rdx, 0x7FF9E8C70048
       call     CORINFO_HELP_DELEGATEPROFILE32
       mov      rax, gword ptr [rbp-0x50]
       mov      gword ptr [rbp-0x60], rax
       mov      rax, gword ptr [rbp-0x60]
       mov      rcx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rcx+0x48]
       mov      edx, dword ptr [rbp-0x44]
       cmp      edx, dword ptr [rcx+0x08]
       jae      SHORT G_M000_IG08
       mov      r8d, edx
       lea      rcx, bword ptr [rcx+4*r8+0x10]
       mov      r8d, dword ptr [rcx]
       mov      rdx, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       mov      rax, gword ptr [rbp-0x60]
       call     [rax+0x18]System.Func`3[System.__Canon,int,ulong]:Invoke(System.__Canon,int):ulong:this
       add      rax, qword ptr [rbp-0x40]
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x00AF
       mov      eax, dword ptr [rbp-0x54]
       dec      eax
       mov      dword ptr [rbp-0x54], eax
       cmp      dword ptr [rbp-0x54], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x00BD
       lea      rcx, [rbp-0x54]
       mov      edx, 29
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x00CD
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x20]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C70150
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x00EC
       add      rsp, 128
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x00F5
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 251

; Assembly listing for method Driver:Scan(Scene,System.Func`3[Scene,int,ulong],int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x1d
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 58

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 72
       mov      qword ptr [rsp+0xC8], r14
       mov      qword ptr [rsp+0xC0], rdi
       mov      qword ptr [rsp+0xB8], rsi
       mov      qword ptr [rsp+0xB0], rbx
       mov      rbx, gword ptr [rsp+0xE0]
       mov      rsi, gword ptr [rsp+0xE8]
       mov      edi, dword ptr [rsp+0xF0]
       mov      rbp, qword ptr [rsp+0x90]
       mov      r8d, dword ptr [rsp+0x8C]

G_M000_IG02:                ;; offset=0x004C
       cmp      r8d, edi
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x0051
       mov      r14d, r8d

G_M000_IG04:                ;; offset=0x0054
       mov      r8, gword ptr [rbx+0x48]
       cmp      r14d, dword ptr [r8+0x08]
       jae      SHORT G_M000_IG07
       mov      r8d, dword ptr [r8+4*r14+0x10]
       mov      rdx, rbx
       mov      rcx, gword ptr [rsi+0x10]
       call     [rsi+0x18]System.Func`3[System.__Canon,int,ulong]:Invoke(System.__Canon,int):ulong:this
       add      rbp, rax
       inc      r14d
       cmp      r14d, edi
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0078
       mov      rax, rbp

G_M000_IG06:                ;; offset=0x007B
       add      rsp, 176
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r14
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0089
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 143

; Assembly listing for method Hot:Native(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 100
; No PGO data
; 0 inlinees with PGO data; 1 single block inlinees; 2 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 80

G_M000_IG02:                ;; offset=0x0005
       mov      r8, gword ptr [rcx+0x10]
       mov      rcx, gword ptr [rcx+0x18]
       cmp      edx, dword ptr [rcx+0x08]
       jae      G_M000_IG06
       mov      edx, edx
       lea      rdx, [rdx+2*rdx]
       vmovdqu  xmm0, xmmword ptr [rcx+8*rdx+0x10]
       vmovdqu  xmmword ptr [rsp+0x28], xmm0
       mov      rax, qword ptr [rcx+8*rdx+0x20]
       mov      qword ptr [rsp+0x38], rax
       mov      rcx, r8
       lea      r8, [rsp+0x28]
       lea      rdx, [rsp+0x40]
       cmp      dword ptr [rcx], ecx
       call     [Spatial.Next.OccupancyView:Mask(Spatial.Next.GridPoint):System.ValueTuple`2[ulong,ulong]:this]
       mov      rax, qword ptr [rsp+0x40]
       mov      rcx, qword ptr [rsp+0x48]
       test     rax, rcx
       jne      SHORT G_M000_IG04
       test     rcx, rcx
       jne      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x005B
       add      rsp, 80
       pop      rbx
       ret

G_M000_IG04:                ;; offset=0x0061
       mov      rcx, 0x7FF9E8970280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x26EC6046960
       call     [System.ArgumentException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG05:                ;; offset=0x008F
       mov      rcx, 0x7FF9E8B62798
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x26EC60469A8
       call     [System.IO.InvalidDataException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG06:                ;; offset=0x00BD
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 195

; Assembly listing for method Hot:Rebuild(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 100
; No PGO data
; 0 inlinees with PGO data; 5 single block inlinees; 2 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 80

G_M000_IG02:                ;; offset=0x0005
       mov      r8, gword ptr [rcx+0x20]
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG06
       mov      edx, edx
       lea      rdx, [rdx+2*rdx]
       lea      r8, bword ptr [r8+8*rdx+0x10]
       mov      rdx, qword ptr [r8]
       mov      rax, qword ptr [r8+0x08]
       mov      r8, qword ptr [r8+0x10]
       mov      rcx, gword ptr [rcx+0x10]
       mov      qword ptr [rsp+0x28], rdx
       mov      qword ptr [rsp+0x30], rax
       mov      qword ptr [rsp+0x38], r8
       lea      r8, [rsp+0x28]
       lea      rdx, [rsp+0x40]
       cmp      dword ptr [rcx], ecx
       call     [Spatial.Next.OccupancyView:Mask(Spatial.Next.GridPoint):System.ValueTuple`2[ulong,ulong]:this]
       mov      rax, qword ptr [rsp+0x40]
       mov      rcx, qword ptr [rsp+0x48]
       test     rax, rcx
       jne      SHORT G_M000_IG04
       test     rcx, rcx
       jne      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x0062
       add      rsp, 80
       pop      rbx
       ret

G_M000_IG04:                ;; offset=0x0068
       mov      rcx, 0x7FF9E8970280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x26EC6046960
       call     [System.ArgumentException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG05:                ;; offset=0x0096
       mov      rcx, 0x7FF9E8B62798
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x26EC60469A8
       call     [System.IO.InvalidDataException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG06:                ;; offset=0x00C4
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 202

; Assembly listing for method Hot:Checked(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 100
; No PGO data
; 0 inlinees with PGO data; 7 single block inlinees; 5 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbx
       sub      rsp, 80

G_M000_IG02:                ;; offset=0x0005
       mov      r10, gword ptr [rcx+0x10]
       mov      rax, gword ptr [rcx+0x28]
       cmp      edx, dword ptr [rax+0x08]
       jae      G_M000_IG09
       mov      edx, edx
       lea      rdx, [rdx+2*rdx]
       lea      rax, bword ptr [rax+8*rdx+0x10]
       mov      r8, qword ptr [rax]
       mov      rcx, qword ptr [rax+0x08]
       mov      r9, qword ptr [rax+0x10]
       mov      rdx, 0x20C49BA5E353F7CF
       mov      rax, rdx
       imul     rdx:rax, r8
       mov      r11, rdx
       shr      r11, 63
       sar      rdx, 7
       add      r11, rdx
       imul     rax, r11, 0x3E8
       sub      r8, rax
       jne      G_M000_IG04
       mov      rdx, 0x20C49BA5E353F7CF
       mov      rax, rdx
       imul     rdx:rax, rcx
       mov      r8, rdx
       shr      r8, 63
       sar      rdx, 7
       add      r8, rdx
       imul     rax, r8, 0x3E8
       sub      rcx, rax
       jne      G_M000_IG05
       mov      rdx, 0x20C49BA5E353F7CF
       mov      rax, rdx
       imul     rdx:rax, r9
       mov      rcx, rdx
       shr      rcx, 63
       sar      rdx, 7
       add      rdx, rcx
       imul     rcx, rdx, 0x3E8
       sub      r9, rcx
       jne      G_M000_IG06
       mov      qword ptr [rsp+0x28], r11
       mov      qword ptr [rsp+0x30], r8
       mov      qword ptr [rsp+0x38], rdx
       lea      r8, [rsp+0x28]
       lea      rdx, [rsp+0x40]
       mov      rcx, r10
       cmp      dword ptr [rcx], ecx
       call     [Spatial.Next.OccupancyView:Mask(Spatial.Next.GridPoint):System.ValueTuple`2[ulong,ulong]:this]
       mov      rax, qword ptr [rsp+0x40]
       mov      rcx, qword ptr [rsp+0x48]
       test     rax, rcx
       jne      SHORT G_M000_IG07
       test     rcx, rcx
       jne      G_M000_IG08

G_M000_IG03:                ;; offset=0x00F2
       add      rsp, 80
       pop      rbx
       ret

G_M000_IG04:                ;; offset=0x00F8
       mov      rcx, 0x7FF9E8B40F38
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       call     [System.ArithmeticException:.ctor():this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG05:                ;; offset=0x011C
       mov      rcx, 0x7FF9E8B40F38
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       call     [System.ArithmeticException:.ctor():this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG06:                ;; offset=0x0140
       mov      rcx, 0x7FF9E8B40F38
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       call     [System.ArithmeticException:.ctor():this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG07:                ;; offset=0x0164
       mov      rcx, 0x7FF9E8970280
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x26EC6046960
       call     [System.ArgumentException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG08:                ;; offset=0x0192
       mov      rcx, 0x7FF9E8B62798
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x26EC60469A8
       call     [System.IO.InvalidDataException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG09:                ;; offset=0x01C0
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 454

; Assembly listing for method Driver:Scan(Scene,System.Func`3[Scene,int,ulong],int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Dynamic PGO
; rsp based frame
; partially interruptible
; with Dynamic PGO: fgCalledCount is 66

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

; Assembly listing for method Hot:StaticCalls(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 128
       lea      rbp, [rsp+0x80]
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      dword ptr [rbp-0x44], eax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0020
       mov      dword ptr [rbp-0x48], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x0034
       mov      rcx, 0x7FF9E8C44AD0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x28]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [Boundary.Ops:RootKey(Boundary.P3):long]
       add      rax, qword ptr [rbp-0x40]
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x0093
       mov      eax, dword ptr [rbp-0x48]
       dec      eax
       mov      dword ptr [rbp-0x48], eax
       cmp      dword ptr [rbp-0x48], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x00A1
       lea      rcx, [rbp-0x48]
       mov      edx, 37
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x00B1
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44AD4
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x00D0
       add      rsp, 128
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x00D9
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 223

; Assembly listing for method Hot:Identity(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 160
       lea      rbp, [rsp+0xA0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0026
       mov      dword ptr [rbp-0x74], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      G_M000_IG04

G_M000_IG03:                ;; offset=0x003D
       mov      rcx, 0x7FF9E8C44A10
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x18]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [Spatial.Next.GridPoint:get_X():long:this]
       sar      rax, 4
       imul     rax, rax, 31
       mov      qword ptr [rbp-0x68], rax
       lea      rcx, [rbp-0x60]
       call     [Spatial.Next.GridPoint:get_Y():long:this]
       sar      rax, 4
       imul     rax, rax, 7
       add      rax, qword ptr [rbp-0x68]
       mov      qword ptr [rbp-0x70], rax
       lea      rcx, [rbp-0x60]
       call     [Spatial.Next.GridPoint:get_Z():long:this]
       sar      rax, 4
       mov      rcx, qword ptr [rbp-0x40]
       add      rcx, qword ptr [rbp-0x70]
       add      rax, rcx
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x00D7
       mov      eax, dword ptr [rbp-0x74]
       dec      eax
       mov      dword ptr [rbp-0x74], eax
       cmp      dword ptr [rbp-0x74], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x00E5
       lea      rcx, [rbp-0x74]
       mov      edx, 69
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x00F5
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44A14
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x0114
       add      rsp, 160
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x011D
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 291

; Assembly listing for method Hot:Copy(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 208
       lea      rbp, [rsp+0xD0]
       xor      eax, eax
       mov      qword ptr [rbp-0x78], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x70], ymm4
       vmovdqa  xmmword ptr [rbp-0x50], xmm4
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x002F
       mov      dword ptr [rbp-0x9C], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      G_M000_IG04

G_M000_IG03:                ;; offset=0x0049
       mov      rcx, 0x7FF9E8C44A48
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x20]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_X():long:this]
       mov      qword ptr [rbp-0x80], rax
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Y():long:this]
       mov      qword ptr [rbp-0x88], rax
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Z():long:this]
       mov      qword ptr [rbp-0xA8], rax
       mov      r9, qword ptr [rbp-0xA8]
       lea      rcx, [rbp-0x78]
       mov      rdx, qword ptr [rbp-0x80]
       mov      r8, qword ptr [rbp-0x88]
       call     [Spatial.Next.GridPoint:.ctor(long,long,long):this]
       lea      rcx, [rbp-0x78]
       call     [Spatial.Next.GridPoint:get_X():long:this]
       sar      rax, 4
       imul     rax, rax, 31
       mov      qword ptr [rbp-0x90], rax
       lea      rcx, [rbp-0x78]
       call     [Spatial.Next.GridPoint:get_Y():long:this]
       sar      rax, 4
       imul     rax, rax, 7
       add      rax, qword ptr [rbp-0x90]
       mov      qword ptr [rbp-0x98], rax
       lea      rcx, [rbp-0x78]
       call     [Spatial.Next.GridPoint:get_Z():long:this]
       sar      rax, 4
       mov      rcx, qword ptr [rbp-0x40]
       add      rcx, qword ptr [rbp-0x98]
       add      rax, rcx
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x013B
       mov      eax, dword ptr [rbp-0x9C]
       dec      eax
       mov      dword ptr [rbp-0x9C], eax
       cmp      dword ptr [rbp-0x9C], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x0152
       lea      rcx, [rbp-0x9C]
       mov      edx, 97
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x0165
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44A4C
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x0184
       add      rsp, 208
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x018D
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 403

; Assembly listing for method Hot:Shared(Scene,int):ulong (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 208
       lea      rbp, [rsp+0xD0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx
       mov      dword ptr [rbp+0x18], edx

G_M000_IG02:                ;; offset=0x0026
       mov      dword ptr [rbp-0x8C], 0x3E8
       xor      eax, eax
       mov      qword ptr [rbp-0x40], rax
       xor      eax, eax
       mov      dword ptr [rbp-0x44], eax
       jmp      G_M000_IG04

G_M000_IG03:                ;; offset=0x0040
       mov      rcx, 0x7FF9E8C44A80
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, gword ptr [rax+0x20]
       mov      ecx, dword ptr [rbp-0x44]
       and      ecx, 255
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG08
       mov      edx, ecx
       imul     rdx, rdx, 24
       lea      rax, bword ptr [rax+rdx+0x10]
       vmovdqu  xmm0, xmmword ptr [rax]
       vmovdqu  xmmword ptr [rbp-0x60], xmm0
       mov      rcx, qword ptr [rax+0x10]
       mov      qword ptr [rbp-0x50], rcx
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_X():long:this]
       mov      qword ptr [rbp-0x68], rax
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Y():long:this]
       mov      qword ptr [rbp-0x70], rax
       vxorps   xmm0, xmm0, xmm0
       vmovdqu  xmmword ptr [rbp-0x88], xmm0
       vmovdqu  xmmword ptr [rbp-0x80], xmm0
       lea      rcx, [rbp-0x60]
       call     [SpatialLab.GridPoint:get_Z():long:this]
       mov      qword ptr [rbp-0x98], rax
       mov      r9, qword ptr [rbp-0x98]
       lea      rcx, [rbp-0x88]
       mov      rdx, qword ptr [rbp-0x68]
       mov      r8, qword ptr [rbp-0x70]
       call     [Boundary.P3:.ctor(long,long,long):this]
       vmovdqu  xmm0, xmmword ptr [rbp-0x88]
       vmovdqu32 xmmword ptr [rbp-0xB0], xmm0
       mov      rax, qword ptr [rbp-0x78]
       mov      qword ptr [rbp-0xA0], rax
       lea      rcx, [rbp-0xB0]
       call     [Boundary.Ops:RootKey(Boundary.P3):long]
       add      rax, qword ptr [rbp-0x40]
       mov      qword ptr [rbp-0x40], rax
       mov      eax, dword ptr [rbp-0x44]
       inc      eax
       mov      dword ptr [rbp-0x44], eax

G_M000_IG04:                ;; offset=0x0116
       mov      eax, dword ptr [rbp-0x8C]
       dec      eax
       mov      dword ptr [rbp-0x8C], eax
       cmp      dword ptr [rbp-0x8C], 0
       jg       SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x012D
       lea      rcx, [rbp-0x8C]
       mov      edx, 64
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG06:                ;; offset=0x0140
       mov      eax, dword ptr [rbp-0x44]
       cmp      eax, dword ptr [rbp+0x18]
       jl       G_M000_IG03
       mov      rcx, 0x7FF9E8C44A84
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, qword ptr [rbp-0x40]

G_M000_IG07:                ;; offset=0x015F
       add      rsp, 208
       pop      rbp
       ret

G_M000_IG08:                ;; offset=0x0168
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 366

; Assembly listing for method Hot:StaticCalls(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x25
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 2
; 0 inlinees with PGO data; 4 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xA8], rbx
       mov      rcx, gword ptr [rsp+0xC0]
       mov      eax, dword ptr [rsp+0xC8]
       mov      r8, qword ptr [rsp+0x70]
       mov      edx, dword ptr [rsp+0x6C]

G_M000_IG02:                ;; offset=0x0025
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x0029
       mov      rcx, gword ptr [rcx+0x28]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x002D
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x007E
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0081
       add      rsp, 168
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x008B
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 145

; Assembly listing for method Hot:Identity(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x45
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 1
; 0 inlinees with PGO data; 3 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xC8], rbx
       mov      rcx, gword ptr [rsp+0xE0]
       mov      eax, dword ptr [rsp+0xE8]
       mov      r8, qword ptr [rsp+0x90]
       mov      edx, dword ptr [rsp+0x8C]

G_M000_IG02:                ;; offset=0x002B
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x002F
       mov      rcx, gword ptr [rcx+0x18]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0033
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0084
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0087
       add      rsp, 200
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0091
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 151

; Assembly listing for method Hot:Copy(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x61
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 1
; 0 inlinees with PGO data; 7 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xF8], rbx
       mov      rcx, gword ptr [rsp+0x110]
       mov      eax, dword ptr [rsp+0x118]
       mov      r8, qword ptr [rsp+0xC0]
       mov      edx, dword ptr [rsp+0xBC]

G_M000_IG02:                ;; offset=0x002B
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x002F
       mov      rcx, gword ptr [rcx+0x20]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0033
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0084
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0087
       add      rsp, 248
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0091
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 151

; Assembly listing for method Hot:Shared(Scene,int):ulong (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x40
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 1
; 0 inlinees with PGO data; 8 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       sub      rsp, 40
       mov      qword ptr [rsp+0xF8], rbx
       mov      rcx, gword ptr [rsp+0x110]
       mov      eax, dword ptr [rsp+0x118]
       mov      r8, qword ptr [rsp+0xC0]
       mov      edx, dword ptr [rsp+0xBC]

G_M000_IG02:                ;; offset=0x002B
       cmp      edx, eax
       jge      SHORT G_M000_IG05

G_M000_IG03:                ;; offset=0x002F
       mov      rcx, gword ptr [rcx+0x20]
       align    [0 bytes for IG04]

G_M000_IG04:                ;; offset=0x0033
       mov      r10, rcx
       movzx    r9, dl
       cmp      r9d, dword ptr [r10+0x08]
       jae      SHORT G_M000_IG07
       lea      r9, [r9+2*r9]
       lea      r10, bword ptr [r10+8*r9+0x10]
       mov      r9, qword ptr [r10]
       mov      r11, qword ptr [r10+0x08]
       mov      r10, qword ptr [r10+0x10]
       sar      r9, 4
       mov      rbx, r9
       shl      rbx, 5
       sub      rbx, r9
       add      r8, rbx
       sar      r11, 4
       lea      r9, [8*r11]
       sub      r9, r11
       add      r8, r9
       sar      r10, 4
       add      r8, r10
       inc      edx
       cmp      edx, eax
       jl       SHORT G_M000_IG04

G_M000_IG05:                ;; offset=0x0084
       mov      rax, r8

G_M000_IG06:                ;; offset=0x0087
       add      rsp, 248
       pop      rbx
       pop      rbp
       ret

G_M000_IG07:                ;; offset=0x0091
       call     CORINFO_HELP_RNGCHKFAIL
       int3

; Total bytes of code 151

; Assembly listing for method Hot:StaticCalls(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Dynamic PGO
; rsp based frame
; fully interruptible
; with Dynamic PGO: fgCalledCount is 1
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

; Assembly listing for method Hot:Identity(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Dynamic PGO
; rsp based frame
; fully interruptible
; with Dynamic PGO: fgCalledCount is 100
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

; Assembly listing for method Hot:Copy(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Dynamic PGO
; rsp based frame
; fully interruptible
; with Dynamic PGO: fgCalledCount is 100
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

; Assembly listing for method Hot:Shared(Scene,int):ulong (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Dynamic PGO
; rsp based frame
; fully interruptible
; with Dynamic PGO: fgCalledCount is 100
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
