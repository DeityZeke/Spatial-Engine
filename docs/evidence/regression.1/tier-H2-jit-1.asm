; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; fully interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 736
       lea      rbp, [rsp+0x2E0]
       xor      eax, eax
       mov      qword ptr [rbp-0x2B8], rax
       vxorps   xmm4, xmm4, xmm4
       mov      rax, -624

G_M000_IG117:                ;; offset=0x0027
       vmovdqa  xmmword ptr [rbp+rax-0x40], xmm4
       vmovdqa  xmmword ptr [rbp+rax-0x30], xmm4
       vmovdqa  xmmword ptr [rbp+rax-0x20], xmm4
       add      rax, 48
       jne      SHORT G_M000_IG117
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx

G_M000_IG02:                ;; offset=0x0047
       mov      dword ptr [rbp-0x1EC], 0x3E8
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG03:                ;; offset=0x0066
       jmp      SHORT G_M000_IG05

G_M000_IG04:                ;; offset=0x0068
       mov      rcx, 0x7FF9E8D21D70
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      byte  ptr [rax+0x59], 0

G_M000_IG05:                ;; offset=0x008F
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG07

G_M000_IG06:                ;; offset=0x00A6
       lea      rcx, [rbp-0x1EC]
       mov      edx, 27
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG07:                ;; offset=0x00B9
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      SHORT G_M000_IG04

G_M000_IG08:                ;; offset=0x00D1
       call     G_M000_IG95
       nop

G_M000_IG09:                ;; offset=0x00D7
       xor      eax, eax
       mov      dword ptr [rbp-0x54], eax
       jmp      G_M000_IG27

G_M000_IG10:                ;; offset=0x00E1
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x88]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.SortedList`2[int,System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:get_Values():System.Collections.Generic.IList`1[System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:this]
       mov      gword ptr [rbp-0x1C8], rax
       mov      rcx, gword ptr [rbp-0x1C8]
       mov      rdx, 0x7FF9E8D21D78
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1C8]
       mov      gword ptr [rbp-0x1F8], rax
       mov      rcx, gword ptr [rbp-0x1F8]
       lea      rdx, [rbp-0x180]
       mov      r8d, dword ptr [rbp-0x54]
       mov      r11, 0x7FF9E87E0180
       call     [r11]System.Collections.Generic.IList`1[System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:get_Item(int):System.ValueTuple`2[SpatialLab.Smoke.Site,double]:this
       mov      rax, qword ptr [rbp-0x178]
       mov      qword ptr [rbp-0x68], rax
       mov      eax, dword ptr [rbp-0x170]
       mov      dword ptr [rbp-0x60], eax
       vmovsd   xmm0, qword ptr [rbp-0x180]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG11
       je       G_M000_IG26

G_M000_IG11:                ;; offset=0x0169
       mov      rax, qword ptr [rbp-0x68]
       mov      qword ptr [rbp-0x208], rax
       mov      eax, dword ptr [rbp-0x60]
       mov      dword ptr [rbp-0x200], eax
       lea      rdx, [rbp-0x208]
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8d, 1
       call     [SpatialLab.Smoke.SmokeField:Touch(SpatialLab.Smoke.Site,bool):this]
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x27C], 3
       jne      SHORT G_M000_IG12
       mov      dword ptr [rbp-0x6C], -4
       jmp      G_M000_IG22

G_M000_IG12:                ;; offset=0x01AD
       mov      rcx, 0x7FF9E8D21E80
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG26

G_M000_IG13:                ;; offset=0x01C1
       mov      dword ptr [rbp-0x70], -4
       jmp      G_M000_IG19

G_M000_IG14:                ;; offset=0x01CD
       mov      dword ptr [rbp-0x74], -4
       jmp      G_M000_IG16

G_M000_IG15:                ;; offset=0x01D9
       mov      rcx, 0x7FF9E8D21E84
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x68]
       call     [SpatialLab.Smoke.Site:get_X():int:this]
       add      eax, dword ptr [rbp-0x6C]
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x184], eax
       lea      rcx, [rbp-0x68]
       call     [SpatialLab.Smoke.Site:get_Y():int:this]
       add      eax, dword ptr [rbp-0x70]
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x188], eax
       xor      eax, eax
       mov      qword ptr [rbp-0x198], rax
       mov      dword ptr [rbp-0x190], eax
       lea      rcx, [rbp-0x68]
       call     [SpatialLab.Smoke.Site:get_Z():int:this]
       add      eax, dword ptr [rbp-0x74]
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x20C], eax
       mov      r9d, dword ptr [rbp-0x20C]
       lea      rcx, [rbp-0x198]
       mov      edx, dword ptr [rbp-0x184]
       mov      r8d, dword ptr [rbp-0x188]
       call     [SpatialLab.Smoke.Site:.ctor(int,int,int):this]
       mov      rax, qword ptr [rbp-0x198]
       mov      qword ptr [rbp-0x220], rax
       mov      eax, dword ptr [rbp-0x190]
       mov      dword ptr [rbp-0x218], eax
       lea      rdx, [rbp-0x220]
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8d, 1
       call     [SpatialLab.Smoke.SmokeField:Touch(SpatialLab.Smoke.Site,bool):this]
       mov      eax, dword ptr [rbp-0x74]
       add      eax, 4
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x74], eax

G_M000_IG16:                ;; offset=0x02A3
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG18

G_M000_IG17:                ;; offset=0x02BA
       lea      rcx, [rbp-0x1EC]
       mov      edx, 180
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG18:                ;; offset=0x02CD
       cmp      dword ptr [rbp-0x74], 4
       jle      G_M000_IG15
       mov      rcx, 0x7FF9E8D21E88
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x70]
       add      eax, 4
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x70], eax

G_M000_IG19:                ;; offset=0x02F5
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG21

G_M000_IG20:                ;; offset=0x030C
       lea      rcx, [rbp-0x1EC]
       mov      edx, 191
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG21:                ;; offset=0x031F
       cmp      dword ptr [rbp-0x70], 4
       jle      G_M000_IG14
       mov      rcx, 0x7FF9E8D21E8C
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x6C]
       add      eax, 4
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x6C], eax

G_M000_IG22:                ;; offset=0x0347
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG24

G_M000_IG23:                ;; offset=0x035E
       lea      rcx, [rbp-0x1EC]
       mov      edx, 200
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG24:                ;; offset=0x0371
       cmp      dword ptr [rbp-0x6C], 4
       jle      G_M000_IG13

G_M000_IG25:                ;; offset=0x037B
       mov      rcx, 0x7FF9E8D21E90
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG26:                ;; offset=0x038A
       mov      rcx, 0x7FF9E8D21E94
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x54]
       add      eax, 1
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x54], eax

G_M000_IG27:                ;; offset=0x03A8
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG29

G_M000_IG28:                ;; offset=0x03BF
       lea      rcx, [rbp-0x1EC]
       mov      edx, 208
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG29:                ;; offset=0x03D2
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Sources():int:this]
       cmp      eax, dword ptr [rbp-0x54]
       jg       G_M000_IG10
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x274], 16
       jle      G_M000_IG45
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG30:                ;; offset=0x0415
       jmp      G_M000_IG41

G_M000_IG31:                ;; offset=0x041A
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0x80], rax
       mov      rax, gword ptr [rbp-0x80]
       vmovsd   xmm0, qword ptr [rax+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG33
       jne      SHORT G_M000_IG33
       mov      rax, gword ptr [rbp-0x80]
       movzx    rax, byte  ptr [rax+0x59]
       test     eax, eax
       je       SHORT G_M000_IG34

G_M000_IG32:                ;; offset=0x0453
       mov      rcx, 0x7FF9E8D21E98
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG33:                ;; offset=0x0462
       xor      eax, eax
       mov      dword ptr [rbp-0x84], eax
       jmp      G_M000_IG37

G_M000_IG34:                ;; offset=0x046F
       mov      rcx, 0x7FF9E8D21E9C
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG41

G_M000_IG35:                ;; offset=0x0483
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG36:                ;; offset=0x0489
       mov      rcx, 0x7FF9E8D21EA0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0x80]
       mov      r9d, dword ptr [rax+0x50]
       mov      rax, gword ptr [rbp-0x80]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x80]
       lea      rcx, bword ptr [rax+0x5C]
       lea      rdx, [rbp-0x98]
       mov      r8d, dword ptr [rbp-0x84]
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x1B0]
       lea      rcx, [rbp-0x98]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       mov      rax, qword ptr [rbp-0x1B0]
       mov      qword ptr [rbp-0x230], rax
       mov      eax, dword ptr [rbp-0x1A8]
       mov      dword ptr [rbp-0x228], eax
       lea      rdx, [rbp-0x230]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rdx, [rbp-0x98]
       mov      rax, gword ptr [rbp-0x80]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x80]
       lea      rcx, bword ptr [rax+0x5C]
       mov      r8d, dword ptr [rbp-0x84]
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x1C0]
       lea      rcx, [rbp-0x98]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       mov      rax, qword ptr [rbp-0x1C0]
       mov      qword ptr [rbp-0x240], rax
       mov      eax, dword ptr [rbp-0x1B8]
       mov      dword ptr [rbp-0x238], eax
       lea      rdx, [rbp-0x240]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      eax, dword ptr [rbp-0x84]
       add      eax, 1
       jo       G_M000_IG35
       mov      dword ptr [rbp-0x84], eax

G_M000_IG37:                ;; offset=0x0589
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG39

G_M000_IG38:                ;; offset=0x05A0
       lea      rcx, [rbp-0x1EC]
       mov      edx, 370
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG39:                ;; offset=0x05B3
       cmp      dword ptr [rbp-0x84], 3
       jl       G_M000_IG36

G_M000_IG40:                ;; offset=0x05C0
       mov      rcx, 0x7FF9E8D21EA4
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG41:                ;; offset=0x05CF
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG43

G_M000_IG42:                ;; offset=0x05E6
       lea      rcx, [rbp-0x1EC]
       mov      edx, 375
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG43:                ;; offset=0x05F9
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG31
       mov      rcx, 0x7FF9E8D21EA8
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG44:                ;; offset=0x0625
       call     G_M000_IG98
       nop

G_M000_IG45:                ;; offset=0x062B
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      eax, eax
       mov      dword ptr [rbp-0x9C], eax

G_M000_IG46:                ;; offset=0x063D
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG48

G_M000_IG47:                ;; offset=0x0654
       lea      rcx, [rbp-0x1EC]
       mov      edx, 412
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG48:                ;; offset=0x0667
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Start():long:this]
       mov      qword ptr [rbp-0xB0], rax
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG49:                ;; offset=0x0697
       jmp      G_M000_IG51

G_M000_IG50:                ;; offset=0x069C
       mov      rcx, 0x7FF9E8D21EB0
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0xB8], rax
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rax+0x28]
       mov      rax, gword ptr [rbp-0xB8]
       vdivsd   xmm0, xmm0, qword ptr [rax+0x18]
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   qword ptr [rax+0x30], xmm0
       xor      eax, eax
       mov      qword ptr [rbp-0xC0], rax
       mov      rax, gword ptr [rbp-0xB8]
       xor      ecx, ecx
       mov      qword ptr [rax+0x48], rcx
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x40], xmm0
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x38], xmm0
       xor      eax, eax
       mov      dword ptr [rbp-0xC4], eax
       mov      rax, gword ptr [rbp-0xB8]
       mov      byte  ptr [rax+0x5A], 0
       mov      rax, gword ptr [rbp-0xB8]
       mov      ecx, dword ptr [rbp-0xC4]
       mov      byte  ptr [rax+0x57], cl
       mov      rax, gword ptr [rbp-0xB8]
       mov      ecx, dword ptr [rbp-0xC4]
       mov      byte  ptr [rax+0x58], cl

G_M000_IG51:                ;; offset=0x0759
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG53

G_M000_IG52:                ;; offset=0x0770
       lea      rcx, [rbp-0x1EC]
       mov      edx, 543
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG53:                ;; offset=0x0783
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG50

G_M000_IG54:                ;; offset=0x079F
       call     G_M000_IG101
       nop

G_M000_IG55:                ;; offset=0x07A5
       xor      eax, eax
       mov      qword ptr [rbp-0xC0], rax
       mov      rax, gword ptr [rbp+0x10]
       xor      ecx, ecx
       mov      qword ptr [rax+0x130], rcx
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x128], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x120], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x118], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x110], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x108], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x100], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0xF8], xmm0
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Evaluations():long:this]
       mov      qword ptr [rbp-0x1A0], rax
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Links():int:this]
       cdqe
       add      rax, qword ptr [rbp-0x1A0]
       jo       G_M000_IG94
       mov      qword ptr [rbp-0x248], rax
       mov      rdx, qword ptr [rbp-0x248]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:set_Evaluations(long):this]
       xor      eax, eax
       mov      qword ptr [rbp-0xA8], rax
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x250], 1
       jne      G_M000_IG64
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:EnumerateFaces():System.Collections.Generic.IEnumerable`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp-0x1D0], rax
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      rdx, 0x7FF9E8D21EB8
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1D0]
       mov      gword ptr [rbp-0x250], rax
       mov      rcx, gword ptr [rbp-0x250]
       mov      r11, 0x7FF9E87E0188
       call     [r11]System.Collections.Generic.IEnumerable`1[SpatialLab.Smoke.SmokeField+Face]:GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this
       mov      gword ptr [rbp-0xD0], rax

G_M000_IG56:                ;; offset=0x08E5
       jmp      G_M000_IG60

G_M000_IG57:                ;; offset=0x08EA
       mov      rcx, 0x7FF9E8D21FC0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0xD0]
       mov      gword ptr [rbp-0x1D8], rax
       mov      rcx, gword ptr [rbp-0x1D8]
       mov      rdx, 0x7FF9E8D21FC8
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1D8]
       mov      gword ptr [rbp-0x258], rax
       mov      rcx, gword ptr [rbp-0x258]
       lea      rdx, [rbp-0xF8]
       mov      r11, 0x7FF9E87E0198
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this

G_M000_IG58:                ;; offset=0x0946
       vmovdqu  ymm0, ymmword ptr [rbp-0xF8]
       vmovdqu32 ymmword ptr [rbp-0x280], ymm0
       mov      rax, qword ptr [rbp-0xD8]
       mov      qword ptr [rbp-0x260], rax

G_M000_IG59:                ;; offset=0x0963
       lea      rdx, [rbp-0x280]
       lea      r8, [rbp-0xA8]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]

G_M000_IG60:                ;; offset=0x097B
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG62

G_M000_IG61:                ;; offset=0x0992
       lea      rcx, [rbp-0x1EC]
       mov      edx, 732
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG62:                ;; offset=0x09A5
       mov      rax, gword ptr [rbp-0xD0]
       mov      gword ptr [rbp-0x1E0], rax
       mov      rcx, gword ptr [rbp-0x1E0]
       mov      rdx, 0x7FF9E8D220D0
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1E0]
       mov      gword ptr [rbp-0x288], rax
       mov      rcx, gword ptr [rbp-0x288]
       mov      r11, 0x7FF9E87E0190
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       jne      G_M000_IG57

G_M000_IG63:                ;; offset=0x09F3
       call     G_M000_IG104
       jmp      G_M000_IG73

G_M000_IG64:                ;; offset=0x09FD
       lea      rdx, [rbp-0x130]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x28]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[SpatialLab.Smoke.SmokeField+Face]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:this]
       nop

G_M000_IG65:                ;; offset=0x0A15
       jmp      SHORT G_M000_IG69

G_M000_IG66:                ;; offset=0x0A17
       mov      rcx, 0x7FF9E8D222EC
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rdx, [rbp-0x158]
       lea      rcx, [rbp-0x130]
       call     [System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this]

G_M000_IG67:                ;; offset=0x0A3A
       vmovdqu  ymm0, ymmword ptr [rbp-0x158]
       vmovdqu  ymmword ptr [rbp-0x2B8], ymm0
       mov      rax, qword ptr [rbp-0x138]
       mov      qword ptr [rbp-0x298], rax

G_M000_IG68:                ;; offset=0x0A58
       lea      rdx, [rbp-0x2B8]
       lea      r8, [rbp-0xA8]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]

G_M000_IG69:                ;; offset=0x0A70
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG71

G_M000_IG70:                ;; offset=0x0A87
       lea      rcx, [rbp-0x1EC]
       mov      edx, 789
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG71:                ;; offset=0x0A9A
       lea      rcx, [rbp-0x130]
       call     [System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG66
       mov      rcx, 0x7FF9E8D222F0
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG72:                ;; offset=0x0ABF
       call     G_M000_IG108
       nop

G_M000_IG73:                ;; offset=0x0AC5
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8, qword ptr [rbp-0xB0]
       mov      edx, 3
       call     [SpatialLab.Smoke.SmokeField:End(int,long):this]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Start():long:this]
       mov      qword ptr [rbp-0xB0], rax
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:Clear():this]
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x27C], 2
       jne      G_M000_IG82
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG74:                ;; offset=0x0B22
       jmp      G_M000_IG78

G_M000_IG75:                ;; offset=0x0B27
       mov      rcx, 0x7FF9E8D222F8
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      SHORT G_M000_IG78

G_M000_IG76:                ;; offset=0x0B38
       mov      rcx, 0x7FF9E8D222FC
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      SHORT G_M000_IG78

G_M000_IG77:                ;; offset=0x0B49
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0x160], rax
       mov      rax, gword ptr [rbp-0x160]
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG75
       mov      rcx, gword ptr [rbp-0x160]
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG76
       mov      rcx, 0x7FF9E8D22300
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       mov      rdx, gword ptr [rbp-0x160]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:Add(System.__Canon):this]

G_M000_IG78:                ;; offset=0x0BA8
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG80

G_M000_IG79:                ;; offset=0x0BBF
       lea      rcx, [rbp-0x1EC]
       mov      edx, 906
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG80:                ;; offset=0x0BD2
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG77
       mov      rcx, 0x7FF9E8D22304
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG81:                ;; offset=0x0BFE
       call     G_M000_IG111
       nop

G_M000_IG82:                ;; offset=0x0C04
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8, qword ptr [rbp-0xB0]
       mov      edx, 2
       call     [SpatialLab.Smoke.SmokeField:End(int,long):this]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:get_Count():int:this]
       test     eax, eax
       je       SHORT G_M000_IG84
       cmp      dword ptr [rbp-0x9C], 2
       jne      SHORT G_M000_IG86

G_M000_IG83:                ;; offset=0x0C37
       mov      rcx, 0x7FF9E8D2230C
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG84:                ;; offset=0x0C46
       mov      rcx, 0x7FF9E8D22310
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Transfers():long:this]
       add      rax, qword ptr [rbp-0xA8]
       jo       G_M000_IG94
       mov      qword ptr [rbp-0x2C0], rax
       mov      rdx, qword ptr [rbp-0x2C0]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:set_Transfers(long):this]
       nop

G_M000_IG85:                ;; offset=0x0C85
       vzeroupper
       add      rsp, 736
       pop      rbp
       ret

G_M000_IG86:                ;; offset=0x0C91
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG87:                ;; offset=0x0CA6
       jmp      SHORT G_M000_IG89

G_M000_IG88:                ;; offset=0x0CA8
       mov      rcx, 0x7FF9E8D22314
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0x168], rax
       mov      rcx, gword ptr [rbp+0x10]
       mov      rdx, gword ptr [rbp-0x168]
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]

G_M000_IG89:                ;; offset=0x0CE3
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG91

G_M000_IG90:                ;; offset=0x0CFA
       lea      rcx, [rbp-0x1EC]
       mov      edx, 0x3F2
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG91:                ;; offset=0x0D0D
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      SHORT G_M000_IG88

G_M000_IG92:                ;; offset=0x0D25
       call     G_M000_IG114
       nop

G_M000_IG93:                ;; offset=0x0D2B
       mov      rcx, 0x7FF9E8D2231C
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x9C]
       add      eax, 1
       jo       SHORT G_M000_IG94
       mov      dword ptr [rbp-0x9C], eax
       jmp      G_M000_IG46

G_M000_IG94:                ;; offset=0x0D50
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG95:                ;; offset=0x0D56
       sub      rsp, 40

G_M000_IG96:                ;; offset=0x0D5A
       mov      rcx, 0x7FF9E8D21D74
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG97:                ;; offset=0x0D7E
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG98:                ;; offset=0x0D86
       sub      rsp, 40

G_M000_IG99:                ;; offset=0x0D8A
       mov      rcx, 0x7FF9E8D21EAC
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG100:                ;; offset=0x0DAE
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG101:                ;; offset=0x0DB6
       sub      rsp, 40

G_M000_IG102:                ;; offset=0x0DBA
       mov      rcx, 0x7FF9E8D21EB4
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG103:                ;; offset=0x0DDE
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG104:                ;; offset=0x0DE6
       sub      rsp, 40

G_M000_IG105:                ;; offset=0x0DEA
       cmp      gword ptr [rbp-0xD0], 0
       je       SHORT G_M000_IG106
       mov      rcx, 0x7FF9E8D221D8
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0xD0]
       mov      gword ptr [rbp-0x1E8], rax
       mov      rcx, gword ptr [rbp-0x1E8]
       mov      rdx, 0x7FF9E8D221E0
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1E8]
       mov      gword ptr [rbp-0x290], rax
       mov      rcx, gword ptr [rbp-0x290]
       mov      r11, 0x7FF9E87E01A0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG106:                ;; offset=0x0E49
       mov      rcx, 0x7FF9E8D222E8
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG107:                ;; offset=0x0E59
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG108:                ;; offset=0x0E61
       sub      rsp, 40

G_M000_IG109:                ;; offset=0x0E65
       mov      rcx, 0x7FF9E8D222F4
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x130]
       call     [System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:Dispose():this]
       nop

G_M000_IG110:                ;; offset=0x0E82
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG111:                ;; offset=0x0E8A
       sub      rsp, 40

G_M000_IG112:                ;; offset=0x0E8E
       mov      rcx, 0x7FF9E8D22308
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG113:                ;; offset=0x0EB2
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG114:                ;; offset=0x0EBA
       sub      rsp, 40

G_M000_IG115:                ;; offset=0x0EBE
       mov      rcx, 0x7FF9E8D22318
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG116:                ;; offset=0x0EE2
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 3818

; Assembly listing for method SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this (Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 464
       lea      rbp, [rsp+0x1D0]
       xor      eax, eax
       mov      qword ptr [rbp-0x148], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 zmmword ptr [rbp-0x140], zmm4
       vmovdqu32 zmmword ptr [rbp-0x100], zmm4
       vmovdqu32 zmmword ptr [rbp-0xC0], zmm4
       vmovdqu32 zmmword ptr [rbp-0x80], zmm4
       vmovdqu32 zmmword ptr [rbp-0x40], zmm4
       mov      gword ptr [rbp+0x10], rcx
       mov      bword ptr [rbp+0x18], rdx
       mov      bword ptr [rbp+0x20], r8

G_M000_IG02:                ;; offset=0x004C
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_A():SpatialLab.Smoke.SmokeField+Node:this]
       mov      gword ptr [rbp-0x08], rax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_B():SpatialLab.Smoke.SmokeField+Node:this]
       mov      gword ptr [rbp-0x10], rax
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG04
       jne      SHORT G_M000_IG04
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   xmm0, qword ptr [rax+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG04
       jne      SHORT G_M000_IG04

G_M000_IG03:                ;; offset=0x0092
       add      rsp, 464
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x009B
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       mov      rax, gword ptr [rbp-0x10]
       vsubsd   xmm0, xmm0, qword ptr [rax+0x30]
       vmovsd   qword ptr [rbp-0x48], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Distance():double:this]
       vmovsd   xmm1, qword ptr [rbp-0x48]
       vdivsd   xmm0, xmm1, xmm0
       vmovsd   qword ptr [rbp-0x18], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmovsd   qword ptr [rbp-0x50], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x50]
       vmovsd   qword ptr [rbp-0x58], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       test     eax, eax
       jne      G_M000_IG07
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Spread():double:this]
       vmovsd   qword ptr [rbp-0x120], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x58]
       vmovsd   qword ptr [rbp-0x128], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x120]
       vmovsd   qword ptr [rbp-0x130], xmm0
       mov      rax, gword ptr [rbp-0x08]
       movzx    rax, byte  ptr [rax+0x56]
       test     eax, eax
       jne      SHORT G_M000_IG05
       mov      rax, gword ptr [rbp-0x10]
       movzx    rax, byte  ptr [rax+0x56]
       test     eax, eax
       jne      SHORT G_M000_IG05
       vmovsd   xmm0, qword ptr [rbp-0x128]
       vmovsd   qword ptr [rbp-0x138], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x130]
       vmovsd   qword ptr [rbp-0x140], xmm0
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       mov      rax, gword ptr [rbp-0x10]
       vaddsd   xmm0, xmm0, qword ptr [rax+0x30]
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD00]
       vmovddup xmm1, qword ptr [reloc @RWD08]
       vminsd   xmm0, xmm1, xmm0
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, qword ptr [reloc @RWD24]
       vmovsd   qword ptr [rbp-0x148], xmm0
       jmp      SHORT G_M000_IG06

G_M000_IG05:                ;; offset=0x0193
       vmovsd   xmm0, qword ptr [rbp-0x128]
       vmovsd   qword ptr [rbp-0x138], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x130]
       vmovsd   qword ptr [rbp-0x140], xmm0
       mov      rax, 0x3FCC28F5C28F5C29
       mov      qword ptr [rbp-0x148], rax

G_M000_IG06:                ;; offset=0x01C0
       vmovsd   xmm0, qword ptr [rbp-0x138]
       vmovsd   qword ptr [rbp-0x78], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x140]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x148]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x18]
       vmovsd   qword ptr [rbp-0x80], xmm0
       jmp      G_M000_IG11

G_M000_IG07:                ;; offset=0x01E9
       vmovsd   xmm0, qword ptr [rbp-0x58]
       vmovsd   qword ptr [rbp-0x60], xmm0
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG08
       je       G_M000_IG09

G_M000_IG08:                ;; offset=0x020C
       mov      rax, gword ptr [rbp-0x08]
       mov      rcx, qword ptr [rax+0x5C]
       mov      qword ptr [rbp-0x110], rcx
       mov      ecx, dword ptr [rax+0x64]
       mov      dword ptr [rbp-0x108], ecx
       mov      rax, gword ptr [rbp-0x08]
       mov      eax, dword ptr [rax+0x50]
       mov      dword ptr [rbp-0x114], eax
       vmovsd   xmm0, qword ptr [rbp-0x60]
       vmovsd   qword ptr [rbp-0x68], xmm0
       mov      rax, qword ptr [rbp-0x110]
       mov      qword ptr [rbp-0x158], rax
       mov      eax, dword ptr [rbp-0x108]
       mov      dword ptr [rbp-0x150], eax
       mov      rcx, gword ptr [rbp-0x08]
       cmp      dword ptr [rcx], ecx
       call     [SpatialLab.Smoke.SmokeField+Node:get_Height():int:this]
       mov      dword ptr [rbp-0x15C], eax
       mov      r9d, dword ptr [rbp-0x15C]
       lea      rdx, [rbp-0x158]
       mov      r8d, dword ptr [rbp-0x114]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovsd   qword ptr [rbp-0x70], xmm0
       jmp      SHORT G_M000_IG10

G_M000_IG09:                ;; offset=0x028D
       vmovsd   xmm0, qword ptr [rbp-0x60]
       vmovsd   qword ptr [rbp-0x68], xmm0
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Rise():double:this]
       vmovsd   qword ptr [rbp-0x70], xmm0

G_M000_IG10:                ;; offset=0x02A6
       vmovsd   xmm0, qword ptr [rbp-0x68]
       vmovsd   qword ptr [rbp-0x78], xmm0
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x70]
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   xmm1, qword ptr [rax+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmovsd   xmm1, qword ptr [rbp-0x18]
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm0, xmm0, xmm1
       vmovsd   qword ptr [rbp-0x80], xmm0

G_M000_IG11:                ;; offset=0x02F1
       vmovsd   xmm0, qword ptr [rbp-0x78]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x80]
       vmovsd   qword ptr [rbp-0x20], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       test     eax, eax
       je       G_M000_IG14
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_ShearMixing():bool:this]
       test     eax, eax
       je       G_M000_IG14
       vmovsd   xmm0, qword ptr [rbp-0x18]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG12
       je       G_M000_IG14

G_M000_IG12:                ;; offset=0x0339
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmovsd   qword ptr [rbp-0xD0], xmm0
       mov      rax, gword ptr [rbp-0x08]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x08]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_X():int:this]
       mov      dword ptr [rbp-0xD4], eax
       mov      rax, gword ptr [rbp-0x10]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x10]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_X():int:this]
       mov      dword ptr [rbp-0x160], eax
       mov      edx, dword ptr [rbp-0x160]
       mov      ecx, dword ptr [rbp-0xD4]
       call     [System.Math:Max(int,int):int]
       mov      dword ptr [rbp-0xD8], eax
       mov      rax, gword ptr [rbp-0x10]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x10]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_Y():int:this]
       mov      dword ptr [rbp-0xDC], eax
       mov      rax, gword ptr [rbp-0x08]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x08]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_Z():int:this]
       mov      dword ptr [rbp-0xE0], eax
       xor      eax, eax
       mov      qword ptr [rbp-0xF0], rax
       mov      dword ptr [rbp-0xE8], eax
       mov      rax, gword ptr [rbp-0x10]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x10]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_Z():int:this]
       mov      dword ptr [rbp-0x164], eax
       mov      edx, dword ptr [rbp-0x164]
       mov      ecx, dword ptr [rbp-0xE0]
       call     [System.Math:Max(int,int):int]
       mov      dword ptr [rbp-0x168], eax
       mov      r9d, dword ptr [rbp-0x168]
       lea      rcx, [rbp-0xF0]
       mov      edx, dword ptr [rbp-0xD8]
       mov      r8d, dword ptr [rbp-0xDC]
       call     [SpatialLab.Smoke.Site:.ctor(int,int,int):this]
       mov      rax, qword ptr [rbp-0xF0]
       mov      qword ptr [rbp-0x100], rax
       mov      eax, dword ptr [rbp-0xE8]
       mov      dword ptr [rbp-0xF8], eax
       mov      rax, qword ptr [rbp-0x100]
       mov      qword ptr [rbp-0x178], rax
       mov      eax, dword ptr [rbp-0xF8]
       mov      dword ptr [rbp-0x170], eax
       mov      rax, gword ptr [rbp-0x10]
       mov      edx, dword ptr [rax+0x50]

G_M000_IG13:                ;; offset=0x0467
       mov      rax, gword ptr [rbp-0x08]
       mov      ecx, dword ptr [rax+0x50]
       call     [System.Math:Min(int,int):int]
       mov      dword ptr [rbp-0x17C], eax
       mov      r8d, dword ptr [rbp-0x17C]
       lea      rdx, [rbp-0x178]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0xD0]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x18]
       vaddsd   xmm0, xmm0, qword ptr [rbp-0x20]
       vmovsd   qword ptr [rbp-0x20], xmm0

G_M000_IG14:                ;; offset=0x04A8
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Drift():SpatialLab.Smoke.SmokeDrift:this]
       test     rax, rax
       jne      SHORT G_M000_IG15
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_ProbeY():System.Nullable`1[int]:this]
       mov      qword ptr [rbp-0x30], rax
       lea      rcx, [rbp-0x30]
       call     [System.Nullable`1[int]:get_HasValue():bool:this]
       test     eax, eax
       je       SHORT G_M000_IG16

G_M000_IG15:                ;; offset=0x04D3
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       mov      dword ptr [rbp-0x84], eax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmovsd   qword ptr [rbp-0x188], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vmovsd   qword ptr [rsp+0x28], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x188]
       vmovsd   qword ptr [rsp+0x20], xmm0
       mov      rdx, gword ptr [rbp-0x08]
       mov      r8, gword ptr [rbp-0x10]
       mov      r9d, dword ptr [rbp-0x84]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovsd   qword ptr [rbp-0x20], xmm0

G_M000_IG16:                ;; offset=0x052A
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x27C], 2
       jne      G_M000_IG17
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       mov      rax, gword ptr [rbp-0x10]
       vsubsd   xmm0, xmm0, qword ptr [rax+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD48]
       vucomisd xmm0, qword ptr [reloc @RWD64]
       jbe      G_M000_IG17
       mov      rax, gword ptr [rbp-0x08]
       movzx    rax, byte  ptr [rax+0x58]
       mov      dword ptr [rbp-0xC4], eax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       mov      dword ptr [rbp-0x18C], eax
       mov      r8d, dword ptr [rbp-0x18C]
       mov      rdx, gword ptr [rbp-0x10]
       mov      rcx, gword ptr [rbp-0x08]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, dword ptr [rbp-0xC4]
       mov      rcx, gword ptr [rbp-0x08]
       mov      byte  ptr [rcx+0x58], al
       mov      rax, gword ptr [rbp-0x10]
       movzx    rax, byte  ptr [rax+0x58]
       mov      dword ptr [rbp-0xC8], eax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       mov      dword ptr [rbp-0x190], eax
       mov      r8d, dword ptr [rbp-0x190]
       mov      rdx, gword ptr [rbp-0x08]
       mov      rcx, gword ptr [rbp-0x10]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, dword ptr [rbp-0xC8]
       mov      rcx, gword ptr [rbp-0x10]
       mov      byte  ptr [rcx+0x58], al

G_M000_IG17:                ;; offset=0x05E3
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG19
       jne      SHORT G_M000_IG19

G_M000_IG18:                ;; offset=0x05F4
       add      rsp, 464
       pop      rbp
       ret

G_M000_IG19:                ;; offset=0x05FD
       mov      rax, bword ptr [rbp+0x20]
       mov      rax, qword ptr [rax]
       mov      qword ptr [rbp-0x38], rax
       mov      rax, qword ptr [rbp-0x38]
       add      rax, 1
       jo       G_M000_IG23
       mov      rcx, bword ptr [rbp+0x20]
       mov      qword ptr [rcx], rax
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x38]
       vsubsd   xmm0, xmm0, qword ptr [rbp-0x20]
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   qword ptr [rax+0x38], xmm0
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   xmm0, qword ptr [rax+0x38]
       vaddsd   xmm0, xmm0, qword ptr [rbp-0x20]
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   qword ptr [rax+0x38], xmm0
       mov      dword ptr [rbp-0x3C], 1
       mov      rax, gword ptr [rbp-0x10]
       mov      byte  ptr [rax+0x57], 1
       mov      rax, gword ptr [rbp-0x08]
       mov      ecx, dword ptr [rbp-0x3C]
       mov      byte  ptr [rax+0x57], cl
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       ja       SHORT G_M000_IG20
       mov      rax, gword ptr [rbp-0x08]
       mov      gword ptr [rbp-0x90], rax
       jmp      SHORT G_M000_IG21

G_M000_IG20:                ;; offset=0x0680
       mov      rax, gword ptr [rbp-0x10]
       mov      gword ptr [rbp-0x90], rax

G_M000_IG21:                ;; offset=0x068B
       mov      rax, gword ptr [rbp-0x90]
       mov      gword ptr [rbp-0x28], rax
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD48]
       vaddsd   xmm0, xmm0, qword ptr [rax+0x40]
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   qword ptr [rax+0x40], xmm0
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   xmm0, qword ptr [rax+0x48]
       vmovsd   qword ptr [rbp-0x98], xmm0
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   xmm0, qword ptr [rax+0x10]
       vmovsd   qword ptr [rbp-0xA0], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x98]
       vmovaps  xmmword ptr [rbp-0xB0], xmm0
       vmovaps  xmm0, xmmword ptr [rbp-0xB0]
       vmovups  xmmword ptr [rbp-0x1A0], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD72]
       vmovsd   xmm1, qword ptr [rbp-0xA0]
       vdivsd   xmm0, xmm1, xmm0
       vmovddup xmm1, qword ptr [reloc @RWD08]
       vminsd   xmm0, xmm1, xmm0
       vmovsd   xmm1, qword ptr [rbp-0x20]
       vandps   xmm1, xmm1, xmmword ptr [reloc @RWD48]
       vmulsd   xmm0, xmm0, xmm1
       vmovaps  xmmword ptr [rbp-0xC0], xmm0
       vmovups  xmm0, xmmword ptr [rbp-0x1A0]
       vrangesd xmm0, xmm0, qword ptr [rbp-0xC0], 5
       vmovaps  xmm1, xmmword ptr [rbp-0xB0]
       vmovaps  xmm2, xmmword ptr [rbp-0xC0]
       vfixupimmsd xmm1, xmm2, qword ptr [reloc @RWD80], 0
       vfixupimmsd xmm0, xmm1, qword ptr [reloc @RWD80], 0
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   qword ptr [rax+0x48], xmm0

G_M000_IG22:                ;; offset=0x076E
       add      rsp, 464
       pop      rbp
       ret

G_M000_IG23:                ;; offset=0x0777
       call     CORINFO_HELP_OVERFLOW
       int3

RWD00  	dq	3FD0000000000000h	;         0.25
RWD08  	dq	3FF0000000000000h	;            1
RWD16  	dq	3FC3333333333333h	;         0.15
RWD24  	dq	3FA1EB851EB851ECh	;        0.035
RWD32  	dq	3FF8000000000000h	;          1.5
RWD40  	dq	3FB70A3D70A3D70Ah	;         0.09
RWD48  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD64  	dq	3FAEB851EB851EB8h	;         0.06
RWD72  	dq	4030000000000000h	;           16
RWD80  	dq	0000000000000001h

; Total bytes of code 1917

; Assembly listing for method SpatialLab.Smoke.SmokeField:get_Transfers():long:this (Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       mov      rbp, rsp
       mov      gword ptr [rbp+0x10], rcx

G_M000_IG02:                ;; offset=0x0008
       mov      rax, gword ptr [rbp+0x10]
       mov      rax, qword ptr [rax+0x1C0]

G_M000_IG03:                ;; offset=0x0013
       pop      rbp
       ret

; Total bytes of code 21

; Assembly listing for method SpatialLab.Smoke.SmokeField:set_Transfers(long):this (Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       mov      rbp, rsp
       mov      gword ptr [rbp+0x10], rcx
       mov      qword ptr [rbp+0x18], rdx

G_M000_IG02:                ;; offset=0x000C
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, qword ptr [rbp+0x18]
       mov      qword ptr [rax+0x1C0], rcx

G_M000_IG03:                ;; offset=0x001B
       pop      rbp
       ret

; Total bytes of code 29

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x315
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 5
; 21 inlinees with PGO data; 195 single block inlinees; 40 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       mov      rax, qword ptr [rbp]
       push     rax
       sub      rsp, 144
       mov      qword ptr [rsp+0x378], r15
       mov      qword ptr [rsp+0x370], r14
       mov      qword ptr [rsp+0x368], r13
       mov      qword ptr [rsp+0x360], r12
       mov      qword ptr [rsp+0x358], rdi
       mov      qword ptr [rsp+0x350], rsi
       mov      qword ptr [rsp+0x348], rbx
       lea      rbp, [rsp+0x90]
       xor      eax, eax
       mov      qword ptr [rbp-0x58], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqa  xmmword ptr [rbp-0x50], xmm4
       mov      qword ptr [rbp-0x40], rax
       mov      rbx, gword ptr [rbp+0x300]
       mov      edi, dword ptr [rbp+0x254]
       mov      rsi, qword ptr [rbp+0x240]

G_M000_IG02:                ;; offset=0x0074
       mov      r14, gword ptr [rbp+0x1C0]
       mov      r15d, dword ptr [rbp+0x1C8]
       mov      r13d, dword ptr [rbp+0x1CC]
       jmp      SHORT G_M000_IG06

G_M000_IG03:                ;; offset=0x008B
       mov      r8, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [r8+0x08]
       jae      G_M000_IG63
       mov      edx, r13d
       lea      rdx, [rdx+4*rdx]

G_M000_IG04:                ;; offset=0x00A0
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp+0x1F0], rcx

G_M000_IG05:                ;; offset=0x00BB
       inc      r13d
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1D0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]

G_M000_IG06:                ;; offset=0x00D5
       cmp      r15d, dword ptr [r14+0x14]
       jne      G_M000_IG55
       cmp      r13d, dword ptr [r14+0x10]
       jb       SHORT G_M000_IG03

G_M000_IG07:                ;; offset=0x00E5
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       vmovdqu  xmmword ptr [rbp+0x1E8], xmm0

G_M000_IG08:                ;; offset=0x00F9
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG11

G_M000_IG09:                ;; offset=0x0102
       mov      gword ptr [rbp+0x300], rbx
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 3
       jbe      G_M000_IG63
       add      r14, 40
       mov      bword ptr [rbp-0x60], r14
       mov      r15, qword ptr [r14]
       lea      rcx, [rbp-0x48]
       mov      rax, 0x7FFA95945F50

G_M000_IG10:                ;; offset=0x0134
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x48]
       sub      rax, rsi
       jo       G_M000_IG64
       add      rax, r15
       jo       G_M000_IG64
       mov      r14, bword ptr [rbp-0x60]
       mov      qword ptr [r14], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG59
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG11:                ;; offset=0x016A
       mov      gword ptr [rbp+0x300], rbx
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG53

G_M000_IG12:                ;; offset=0x017E
       xor      esi, esi

G_M000_IG13:                ;; offset=0x0180
       mov      rbx, gword ptr [rbp+0x300]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG15

G_M000_IG14:                ;; offset=0x019C
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG15:                ;; offset=0x01A8
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG23

G_M000_IG16:                ;; offset=0x01B5
       mov      r13, gword ptr [rbx+0x10]
       mov      r14d, dword ptr [r13+0x14]
       xor      r15d, r15d
       jmp      SHORT G_M000_IG18

G_M000_IG17:                ;; offset=0x01C2
       cmp      r14d, dword ptr [r13+0x14]
       jne      G_M000_IG55

G_M000_IG18:                ;; offset=0x01CC
       cmp      r15d, dword ptr [r13+0x10]
       jae      SHORT G_M000_IG23

G_M000_IG19:                ;; offset=0x01D2
       mov      rcx, gword ptr [r13+0x08]
       cmp      r15d, dword ptr [rcx+0x08]
       jae      G_M000_IG63
       mov      eax, r15d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r15d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG17

G_M000_IG20:                ;; offset=0x01F3
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG17

G_M000_IG21:                ;; offset=0x0200
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       mov      r8d, dword ptr [rdx+0x08]
       cmp      r8d, eax
       jbe      G_M000_IG61

G_M000_IG22:                ;; offset=0x021B
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG17

G_M000_IG23:                ;; offset=0x0234
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG26

G_M000_IG24:                ;; offset=0x023D
       mov      gword ptr [rbp+0x300], rbx
       mov      r13, gword ptr [rbx+0x98]
       cmp      dword ptr [r13+0x08], 2
       jbe      G_M000_IG63
       add      r13, 32
       mov      bword ptr [rbp-0x68], r13
       mov      r14, qword ptr [r13]
       lea      rcx, [rbp-0x58]
       mov      rax, 0x7FFA95945F50

G_M000_IG25:                ;; offset=0x0270
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x58]
       sub      rax, rsi
       jo       G_M000_IG64
       add      rax, r14
       jo       G_M000_IG64
       mov      r13, bword ptr [rbp-0x68]
       mov      qword ptr [r13], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG62
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG26:                ;; offset=0x02A7
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       jne      SHORT G_M000_IG29

G_M000_IG27:                ;; offset=0x02B1
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp+0x248]
       jo       G_M000_IG64
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG28:                ;; offset=0x02CC
       vzeroupper
       add      rsp, 840
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG29:                ;; offset=0x02E3
       cmp      edi, 2
       je       SHORT G_M000_IG27

G_M000_IG30:                ;; offset=0x02E8
       mov      r13, gword ptr [rbx+0x20]
       mov      r14d, dword ptr [r13+0x14]
       xor      r15d, r15d

G_M000_IG31:                ;; offset=0x02F3
       cmp      r15d, dword ptr [r13+0x10]
       jae      SHORT G_M000_IG33

G_M000_IG32:                ;; offset=0x02F9
       mov      rcx, gword ptr [r13+0x08]
       cmp      r15d, dword ptr [rcx+0x08]
       jae      G_M000_IG63
       mov      edx, r15d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r15d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      r14d, dword ptr [r13+0x14]
       je       SHORT G_M000_IG31
       jmp      G_M000_IG55

G_M000_IG33:                ;; offset=0x0329
       add      edi, 1
       jo       G_M000_IG64
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rbp+0x300], rbx
       cmp      byte  ptr [rbx+0x294], 0
       jne      SHORT G_M000_IG40

G_M000_IG34:                ;; offset=0x034B
       xor      esi, esi

G_M000_IG35:                ;; offset=0x034D
       mov      rbx, gword ptr [rbp+0x300]
       mov      r13, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [r13+0x14]
       xor      r15d, r15d

G_M000_IG36:                ;; offset=0x035F
       cmp      r15d, dword ptr [r13+0x10]
       jae      SHORT G_M000_IG42

G_M000_IG37:                ;; offset=0x0365
       mov      rcx, gword ptr [r13+0x08]
       cmp      r15d, dword ptr [rcx+0x08]
       jae      G_M000_IG63
       mov      eax, r15d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r15d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      ecx, ecx
       mov      qword ptr [r12+0x48], rcx

G_M000_IG38:                ;; offset=0x039A
       mov      qword ptr [r12+0x40], rcx

G_M000_IG39:                ;; offset=0x039F
       mov      qword ptr [r12+0x38], rcx
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG36

G_M000_IG40:                ;; offset=0x03B4
       lea      rcx, [rbp-0x40]
       mov      rax, 0x7FFA95945F50

G_M000_IG41:                ;; offset=0x03C2
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x40]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       G_M000_IG35
       jmp      G_M000_IG56

G_M000_IG42:                ;; offset=0x03DD
       xor      ecx, ecx
       mov      qword ptr [rbx+0x130], rcx

G_M000_IG43:                ;; offset=0x03E6
       mov      qword ptr [rbx+0x128], rcx

G_M000_IG44:                ;; offset=0x03ED
       mov      qword ptr [rbx+0x120], rcx

G_M000_IG45:                ;; offset=0x03F4
       mov      qword ptr [rbx+0x118], rcx

G_M000_IG46:                ;; offset=0x03FB
       mov      qword ptr [rbx+0x110], rcx

G_M000_IG47:                ;; offset=0x0402
       mov      qword ptr [rbx+0x108], rcx

G_M000_IG48:                ;; offset=0x0409
       mov      qword ptr [rbx+0x100], rcx

G_M000_IG49:                ;; offset=0x0410
       mov      qword ptr [rbx+0xF8], rcx
       mov      rcx, qword ptr [rbx+0x1C8]
       mov      r14, gword ptr [rbx+0x28]
       mov      eax, dword ptr [r14+0x10]
       add      eax, dword ptr [rbx+0x254]
       jo       G_M000_IG64
       cdqe
       add      rcx, rax
       jo       G_M000_IG64
       mov      qword ptr [rbx+0x1C8], rcx
       xor      ecx, ecx
       mov      qword ptr [rbp+0x248], rcx
       cmp      dword ptr [rbx+0x250], 1
       je       G_M000_IG57

G_M000_IG50:                ;; offset=0x045A
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      G_M000_IG06

G_M000_IG51:                ;; offset=0x0466
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E01B8
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       G_M000_IG58

G_M000_IG52:                ;; offset=0x0482
       lea      rdx, [rbp+0x1F8]
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E01C0
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1F8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG51

G_M000_IG53:                ;; offset=0x04B6
       lea      rcx, [rbp-0x50]
       mov      rax, 0x7FFA95945F50

G_M000_IG54:                ;; offset=0x04C4
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x50]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       G_M000_IG13
       jmp      SHORT G_M000_IG60

G_M000_IG55:                ;; offset=0x04DC
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG56:                ;; offset=0x04E3
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG35

G_M000_IG57:                ;; offset=0x04ED
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       mov      rcx, r14
       mov      edx, -2
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:.ctor(int):this]
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r14
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp+0x220], rax
       jmp      G_M000_IG51

G_M000_IG58:                ;; offset=0x052E
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E01C8
       call     [r11]System.IDisposable:Dispose():this
       jmp      G_M000_IG08

G_M000_IG59:                ;; offset=0x0547
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x300]
       jmp      G_M000_IG11

G_M000_IG60:                ;; offset=0x0558
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG13

G_M000_IG61:                ;; offset=0x0562
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG17

G_M000_IG62:                ;; offset=0x0570
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x300]
       jmp      G_M000_IG26

G_M000_IG63:                ;; offset=0x0581
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG64:                ;; offset=0x0587
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG65:                ;; offset=0x058D
       sub      rsp, 40

G_M000_IG66:                ;; offset=0x0591
       cmp      gword ptr [rbp+0x220], 0
       je       SHORT G_M000_IG68

G_M000_IG67:                ;; offset=0x059B
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E01C8
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG68:                ;; offset=0x05AF
       nop

G_M000_IG69:                ;; offset=0x05B0
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 1464

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x21f
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 5
; 22 inlinees with PGO data; 197 single block inlinees; 40 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       mov      rax, qword ptr [rbp]
       push     rax
       sub      rsp, 144
       mov      qword ptr [rsp+0x378], r15
       mov      qword ptr [rsp+0x370], r14
       mov      qword ptr [rsp+0x368], r13
       mov      qword ptr [rsp+0x360], r12
       mov      qword ptr [rsp+0x358], rdi
       mov      qword ptr [rsp+0x350], rsi
       mov      qword ptr [rsp+0x348], rbx
       lea      rbp, [rsp+0x90]
       xor      eax, eax
       mov      qword ptr [rbp-0x58], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqa  xmmword ptr [rbp-0x50], xmm4
       mov      qword ptr [rbp-0x40], rax
       mov      rbx, gword ptr [rbp+0x300]
       mov      edi, dword ptr [rbp+0x254]
       mov      rsi, qword ptr [rbp+0x240]

G_M000_IG02:                ;; offset=0x0074
       mov      r14, gword ptr [rbp+0x2A0]
       mov      r15d, dword ptr [rbp+0x2B0]
       mov      r13d, dword ptr [rbp+0x2B4]
       jmp      SHORT G_M000_IG06

G_M000_IG03:                ;; offset=0x008B
       mov      r8, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [r8+0x08]
       jae      G_M000_IG63
       mov      edx, r13d
       mov      r12, gword ptr [r8+8*rdx+0x10]
       inc      r13d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      r8d, r8d
       mov      qword ptr [r12+0x48], r8

G_M000_IG04:                ;; offset=0x00C1
       mov      qword ptr [r12+0x40], r8

G_M000_IG05:                ;; offset=0x00C6
       mov      qword ptr [r12+0x38], r8
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0

G_M000_IG06:                ;; offset=0x00D9
       cmp      r15d, dword ptr [r14+0x14]
       jne      G_M000_IG57
       cmp      r13d, dword ptr [r14+0x10]
       jb       SHORT G_M000_IG03

G_M000_IG07:                ;; offset=0x00E9
       xor      r8d, r8d
       mov      qword ptr [rbx+0x130], r8

G_M000_IG08:                ;; offset=0x00F3
       mov      qword ptr [rbx+0x128], r8

G_M000_IG09:                ;; offset=0x00FA
       mov      qword ptr [rbx+0x120], r8

G_M000_IG10:                ;; offset=0x0101
       mov      qword ptr [rbx+0x118], r8

G_M000_IG11:                ;; offset=0x0108
       mov      qword ptr [rbx+0x110], r8

G_M000_IG12:                ;; offset=0x010F
       mov      qword ptr [rbx+0x108], r8

G_M000_IG13:                ;; offset=0x0116
       mov      qword ptr [rbx+0x100], r8

G_M000_IG14:                ;; offset=0x011D
       mov      qword ptr [rbx+0xF8], r8
       mov      r8, qword ptr [rbx+0x1C8]
       mov      r14, gword ptr [rbx+0x28]
       mov      edx, dword ptr [r14+0x10]
       add      edx, dword ptr [rbx+0x254]
       jo       G_M000_IG64
       movsxd   rdx, edx
       add      r8, rdx
       jo       G_M000_IG64
       mov      qword ptr [rbx+0x1C8], r8
       xor      r8d, r8d
       mov      qword ptr [rbp+0x248], r8
       cmp      dword ptr [rbx+0x250], 1
       je       G_M000_IG51

G_M000_IG15:                ;; offset=0x0169
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d

G_M000_IG16:                ;; offset=0x0170
       cmp      r13d, dword ptr [r14+0x10]
       jae      SHORT G_M000_IG20

G_M000_IG17:                ;; offset=0x0176
       mov      r8, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [r8+0x08]
       jae      G_M000_IG63
       lea      rdx, [r13+4*r13]

G_M000_IG18:                ;; offset=0x0189
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp+0x1F0], rcx

G_M000_IG19:                ;; offset=0x01A4
       inc      r13d
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1D0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       cmp      r15d, dword ptr [r14+0x14]
       je       SHORT G_M000_IG16
       jmp      G_M000_IG57

G_M000_IG20:                ;; offset=0x01C9
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       vmovdqu  xmmword ptr [rbp+0x1E8], xmm0

G_M000_IG21:                ;; offset=0x01DD
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG24

G_M000_IG22:                ;; offset=0x01E6
       mov      gword ptr [rbp+0x300], rbx
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 3
       jbe      G_M000_IG63
       add      r14, 40
       mov      bword ptr [rbp-0x60], r14
       mov      r15, qword ptr [r14]
       lea      rcx, [rbp-0x48]
       mov      rax, 0x7FFA95945F50

G_M000_IG23:                ;; offset=0x0218
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x48]
       sub      rax, rsi
       jo       G_M000_IG64
       add      rax, r15
       jo       G_M000_IG64
       mov      r14, bword ptr [rbp-0x60]
       mov      qword ptr [r14], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG59
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG24:                ;; offset=0x024E
       mov      gword ptr [rbp+0x300], rbx
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG55

G_M000_IG25:                ;; offset=0x0262
       xor      esi, esi

G_M000_IG26:                ;; offset=0x0264
       mov      rbx, gword ptr [rbp+0x300]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG28

G_M000_IG27:                ;; offset=0x0280
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG28:                ;; offset=0x028C
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG36

G_M000_IG29:                ;; offset=0x0299
       mov      r14, gword ptr [rbx+0x10]
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      SHORT G_M000_IG31

G_M000_IG30:                ;; offset=0x02A6
       cmp      r15d, dword ptr [r14+0x14]
       jne      G_M000_IG57

G_M000_IG31:                ;; offset=0x02B0
       cmp      r13d, dword ptr [r14+0x10]
       jae      SHORT G_M000_IG36

G_M000_IG32:                ;; offset=0x02B6
       mov      rcx, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [rcx+0x08]
       jae      G_M000_IG63
       mov      eax, r13d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r13d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG30

G_M000_IG33:                ;; offset=0x02D7
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG30

G_M000_IG34:                ;; offset=0x02E4
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       mov      r8d, dword ptr [rdx+0x08]
       cmp      r8d, eax
       jbe      G_M000_IG61

G_M000_IG35:                ;; offset=0x02FF
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG30

G_M000_IG36:                ;; offset=0x0318
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG39

G_M000_IG37:                ;; offset=0x0321
       mov      gword ptr [rbp+0x300], rbx
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 2
       jbe      G_M000_IG63
       add      r14, 32
       mov      bword ptr [rbp-0x68], r14
       mov      r15, qword ptr [r14]
       lea      rcx, [rbp-0x58]
       mov      rax, 0x7FFA95945F50

G_M000_IG38:                ;; offset=0x0353
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x58]
       sub      rax, rsi
       jo       G_M000_IG64
       add      rax, r15
       jo       G_M000_IG64
       mov      r14, bword ptr [rbp-0x68]
       mov      qword ptr [r14], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG62
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG39:                ;; offset=0x0389
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       jne      SHORT G_M000_IG42

G_M000_IG40:                ;; offset=0x0393
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp+0x248]
       jo       G_M000_IG64
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG41:                ;; offset=0x03AE
       vzeroupper
       add      rsp, 840
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG42:                ;; offset=0x03C5
       cmp      edi, 2
       je       SHORT G_M000_IG40

G_M000_IG43:                ;; offset=0x03CA
       mov      r14, gword ptr [rbx+0x20]
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d

G_M000_IG44:                ;; offset=0x03D5
       cmp      r13d, dword ptr [r14+0x10]
       jae      SHORT G_M000_IG46

G_M000_IG45:                ;; offset=0x03DB
       mov      rcx, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [rcx+0x08]
       jae      G_M000_IG63
       mov      edx, r13d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r13d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      r15d, dword ptr [r14+0x14]
       je       SHORT G_M000_IG44
       jmp      G_M000_IG57

G_M000_IG46:                ;; offset=0x040B
       add      edi, 1
       jo       G_M000_IG64
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rbp+0x300], rbx
       cmp      byte  ptr [rbx+0x294], 0
       jne      SHORT G_M000_IG49

G_M000_IG47:                ;; offset=0x042D
       xor      esi, esi

G_M000_IG48:                ;; offset=0x042F
       mov      rbx, gword ptr [rbp+0x300]
       mov      r14, gword ptr [rbx+0x10]
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      G_M000_IG06

G_M000_IG49:                ;; offset=0x0446
       lea      rcx, [rbp-0x40]
       mov      rax, 0x7FFA95945F50

G_M000_IG50:                ;; offset=0x0454
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x40]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       SHORT G_M000_IG48
       jmp      G_M000_IG58

G_M000_IG51:                ;; offset=0x046B
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      r12, rax
       mov      rcx, r12
       mov      edx, -2
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:.ctor(int):this]
       lea      rcx, bword ptr [r12+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp+0x220], rax

G_M000_IG52:                ;; offset=0x04A8
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0220
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG54

G_M000_IG53:                ;; offset=0x04C0
       lea      rdx, [rbp+0x1F8]
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0228
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1F8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG52

G_M000_IG54:                ;; offset=0x04F4
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0230
       call     [r11]System.IDisposable:Dispose():this
       jmp      G_M000_IG21

G_M000_IG55:                ;; offset=0x050D
       lea      rcx, [rbp-0x50]
       mov      rax, 0x7FFA95945F50

G_M000_IG56:                ;; offset=0x051B
       vzeroupper
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x50]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       G_M000_IG26
       jmp      SHORT G_M000_IG60

G_M000_IG57:                ;; offset=0x0533
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG58:                ;; offset=0x053A
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG48

G_M000_IG59:                ;; offset=0x0544
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x300]
       jmp      G_M000_IG24

G_M000_IG60:                ;; offset=0x0555
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG26

G_M000_IG61:                ;; offset=0x055F
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG30

G_M000_IG62:                ;; offset=0x056D
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x300]
       jmp      G_M000_IG39

G_M000_IG63:                ;; offset=0x057E
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG64:                ;; offset=0x0584
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG65:                ;; offset=0x058A
       sub      rsp, 40

G_M000_IG66:                ;; offset=0x058E
       cmp      gword ptr [rbp+0x220], 0
       je       SHORT G_M000_IG68

G_M000_IG67:                ;; offset=0x0598
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0230
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG68:                ;; offset=0x05AC
       nop

G_M000_IG69:                ;; offset=0x05AD
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 1461

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x1b
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 5
; 23 inlinees with PGO data; 205 single block inlinees; 32 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       mov      rax, qword ptr [rbp]
       push     rax
       sub      rsp, 624
       mov      qword ptr [rsp+0x558], r15
       mov      qword ptr [rsp+0x550], r14
       mov      qword ptr [rsp+0x548], r13
       mov      qword ptr [rsp+0x540], r12
       mov      qword ptr [rsp+0x538], rdi
       mov      qword ptr [rsp+0x530], rsi
       mov      qword ptr [rsp+0x528], rbx
       vzeroupper
       vmovaps  xmmword ptr [rsp+0x220], xmm6
       vmovaps  xmmword ptr [rsp+0x210], xmm7
       vmovaps  xmmword ptr [rsp+0x200], xmm8
       vmovaps  xmmword ptr [rsp+0x1F0], xmm9
       lea      rbp, [rsp+0x270]
       xor      eax, eax
       mov      qword ptr [rbp-0x128], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 ymmword ptr [rbp-0x120], ymm4
       vmovdqa32 xmmword ptr [rbp-0x100], xmm4
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG02:                ;; offset=0x0092
       mov      rsi, gword ptr [rbp+0x2A0]
       mov      edi, dword ptr [rbp+0x2B0]
       mov      r14d, dword ptr [rbp+0x2B4]
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG210
       jmp      SHORT G_M000_IG04
       align    [0 bytes for IG03]

G_M000_IG03:                ;; offset=0x00B1
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG253
       mov      eax, r14d
       mov      r15, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       mov      byte  ptr [r15+0x59], 0

G_M000_IG04:                ;; offset=0x00CF
       cmp      r14d, dword ptr [rsi+0x10]
       jb       SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x00D5
       xor      esi, esi
       jmp      G_M000_IG17
       align    [0 bytes for IG06]

G_M000_IG06:                ;; offset=0x00DC
       cmp      r11d, r9d
       jne      G_M000_IG31

G_M000_IG07:                ;; offset=0x00E5
       mov      rcx, gword ptr [rbx+0x08]
       mov      edx, r15d
       and      edx, -16
       mov      r8d, edi
       and      r8d, -16
       mov      r10d, r14d
       and      r10d, -16
       cmp      byte  ptr [rcx], cl
       mov      dword ptr [rbp-0x170], edx
       mov      dword ptr [rbp-0x16C], r8d
       mov      dword ptr [rbp-0x168], r10d
       lea      rdx, [rbp-0x170]
       call     [System.Collections.Generic.Dictionary`2[SpatialLab.Smoke.Site,System.__Canon]:FindValue(SpatialLab.Smoke.Site):byref:this]
       test     rax, rax
       je       G_M000_IG60

G_M000_IG08:                ;; offset=0x0129
       mov      rcx, gword ptr [rax]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG11
       align    [0 bytes for IG09]

G_M000_IG09:                ;; offset=0x0137
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG240
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, r13d
       sub      r11d, eax
       jo       G_M000_IG254
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, r12d
       sub      eax, r10d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      edx, dword ptr [rbp-0x12C]
       mov      eax, edx
       sub      eax, r9d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       imul     ecx, eax, 4
       jo       G_M000_IG254
       add      ecx, r10d
       jo       G_M000_IG254
       imul     ecx, ecx, 4
       jo       G_M000_IG254
       add      ecx, r11d
       jo       G_M000_IG254

G_M000_IG10:                ;; offset=0x01C6
       cmp      ecx, dword ptr [r8+0x08]
       jae      G_M000_IG253
       mov      ecx, ecx
       mov      rcx, gword ptr [r8+8*rcx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG09

G_M000_IG11:                ;; offset=0x01E2
       mov      rdx, rcx

G_M000_IG12:                ;; offset=0x01E5
       test     rdx, rdx
       je       SHORT G_M000_IG15
       cmp      byte  ptr [rdx+0x55], 0
       jne      SHORT G_M000_IG15

G_M000_IG13:                ;; offset=0x01F0
       cmp      dword ptr [rdx+0x50], 1
       jg       G_M000_IG61

G_M000_IG14:                ;; offset=0x01FA
       mov      byte  ptr [rdx+0x59], 1

G_M000_IG15:                ;; offset=0x01FE
       cmp      dword ptr [rbx+0x27C], 3
       je       G_M000_IG68

G_M000_IG16:                ;; offset=0x020B
       inc      esi

G_M000_IG17:                ;; offset=0x020D
       mov      rcx, gword ptr [rbx+0x88]
       cmp      esi, dword ptr [rcx+0x30]
       jge      G_M000_IG90

G_M000_IG18:                ;; offset=0x021D
       mov      rdi, gword ptr [rbx+0x88]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       jne      SHORT G_M000_IG20

G_M000_IG19:                ;; offset=0x022D
       mov      rcx, 0x7FF9E8D22D80
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, r14

G_M000_IG20:                ;; offset=0x025A
       mov      rdx, gword ptr [rax+0x08]
       cmp      byte  ptr [rdx], dl
       cmp      esi, dword ptr [rdx+0x30]
       jge      G_M000_IG244
       mov      rdx, gword ptr [rdx+0x10]
       cmp      esi, dword ptr [rdx+0x08]
       jae      G_M000_IG253
       lea      rcx, [rsi+2*rsi]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       vmovsd   xmm0, qword ptr [rdx]
       mov      r15d, dword ptr [rdx+0x08]
       mov      edi, dword ptr [rdx+0x0C]
       mov      r14d, dword ptr [rdx+0x10]
       mov      dword ptr [rbp-0x15C], r15d
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG21
       je       G_M000_IG16

G_M000_IG21:                ;; offset=0x02A5
       mov      r13d, r15d
       mov      r12d, edi
       mov      eax, r14d
       mov      dword ptr [rbp-0x12C], eax
       mov      r8d, r13d
       and      r8d, -16
       mov      r10d, r12d
       and      r10d, -16
       mov      r9d, eax
       and      r9d, -16
       mov      dword ptr [rbp-0x130], r8d
       mov      dword ptr [rbp-0x134], r10d
       mov      dword ptr [rbp-0x138], r9d
       xor      edx, edx
       sub      edx, dword ptr [rbx+0x274]
       jo       G_M000_IG254
       cmp      r8d, edx
       jl       G_M000_IG07

G_M000_IG22:                ;; offset=0x02F5
       cmp      r8d, dword ptr [rbx+0x274]
       jge      G_M000_IG07

G_M000_IG23:                ;; offset=0x0302
       cmp      r10d, 31
       ja       G_M000_IG07

G_M000_IG24:                ;; offset=0x030C
       cmp      r9d, -16
       jl       G_M000_IG07

G_M000_IG25:                ;; offset=0x0316
       cmp      r9d, 16
       jge      G_M000_IG07

G_M000_IG26:                ;; offset=0x0320
       mov      r11, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x1A8], r11
       cmp      gword ptr [r11+0x08], 0
       je       G_M000_IG32

G_M000_IG27:                ;; offset=0x0336
       mov      rcx, gword ptr [r11+0x18]
       mov      gword ptr [rbp-0x1B8], rcx
       test     rcx, rcx
       jne      G_M000_IG211
       imul     edx, r8d, 0xFFFFFFFFA5555529
       add      edx, r10d
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      edx, r9d
       mov      dword ptr [rbp-0xAC], edx
       mov      rcx, gword ptr [r11+0x08]
       mov      gword ptr [rbp-0x1C8], rcx
       mov      ecx, edx
       imul     rcx, qword ptr [r11+0x30]
       shr      rcx, 32
       inc      rcx
       mov      qword ptr [rbp-0x238], rcx
       mov      rcx, gword ptr [rbp-0x1C8]
       mov      ecx, dword ptr [rcx+0x08]
       imul     rcx, qword ptr [rbp-0x238]
       shr      rcx, 32
       mov      rdx, gword ptr [rbp-0x1C8]
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG253
       mov      ecx, ecx
       lea      rdx, bword ptr [rdx+4*rcx+0x10]
       mov      edx, dword ptr [rdx]
       mov      rcx, gword ptr [r11+0x10]
       xor      r11d, r11d
       mov      dword ptr [rbp-0xB0], r11d
       dec      edx
       cmp      dword ptr [rcx+0x08], edx
       jbe      SHORT G_M000_IG32

G_M000_IG28:                ;; offset=0x03C7
       mov      edx, edx
       shl      rdx, 5
       lea      rdx, bword ptr [rcx+rdx+0x10]
       mov      r11d, dword ptr [rbp-0xAC]
       cmp      dword ptr [rdx+0x08], r11d
       jne      SHORT G_M000_IG31

G_M000_IG29:                ;; offset=0x03DF
       mov      r11d, dword ptr [rdx+0x10]
       mov      dword ptr [rbp-0x13C], r11d
       mov      r11d, dword ptr [rdx+0x14]
       mov      dword ptr [rbp-0x140], r11d
       mov      r11d, dword ptr [rdx+0x18]
       cmp      dword ptr [rbp-0x13C], r8d
       jne      SHORT G_M000_IG31

G_M000_IG30:                ;; offset=0x0402
       cmp      dword ptr [rbp-0x140], r10d
       je       G_M000_IG06

G_M000_IG31:                ;; offset=0x040F
       mov      edx, dword ptr [rdx+0x0C]
       mov      r11d, dword ptr [rbp-0xB0]
       inc      r11d
       cmp      dword ptr [rcx+0x08], r11d
       jb       G_M000_IG245
       cmp      dword ptr [rcx+0x08], edx
       mov      dword ptr [rbp-0xB0], r11d
       ja       SHORT G_M000_IG28

G_M000_IG32:                ;; offset=0x0432
       cmp      dword ptr [rbx+0x244], 0x40000
       jge      G_M000_IG246
       mov      rdx, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x198], rdx
       mov      rcx, 0x7FF9E8D00A40
       call     CORINFO_HELP_NEWSFAST
       mov      gword ptr [rbp-0x1A0], rax
       vmovsd   xmm0, qword ptr [rbx+0x1B0]
       mov      edx, dword ptr [rbp-0x130]
       mov      dword ptr [rax+0x5C], edx
       mov      r8d, dword ptr [rbp-0x134]
       mov      dword ptr [rax+0x60], r8d
       mov      r10d, dword ptr [rbp-0x138]
       mov      dword ptr [rax+0x64], r10d
       mov      dword ptr [rax+0x50], 16
       mov      rcx, 0x4030000000000000
       mov      qword ptr [rax+0x10], rcx
       mov      rcx, 0x4050000000000000
       mov      qword ptr [rax+0x18], rcx
       mov      byte  ptr [rax+0x54], 0
       vmovsd   qword ptr [rax+0x20], xmm0
       mov      dword ptr [rbp-0x144], edx
       mov      dword ptr [rbp-0x148], r8d
       mov      dword ptr [rbp-0x14C], r10d
       mov      r9, gword ptr [rbp-0x198]
       cmp      gword ptr [r9+0x08], 0
       mov      rax, gword ptr [rbp-0x1A0]
       je       G_M000_IG38

G_M000_IG33:                ;; offset=0x04E2
       mov      r9, gword ptr [rbp-0x198]
       mov      r11, gword ptr [r9+0x10]
       mov      gword ptr [rbp-0x1D0], r11
       mov      rcx, gword ptr [r9+0x18]
       mov      gword ptr [rbp-0x1D8], rcx
       test     rcx, rcx
       jne      G_M000_IG221
       imul     edx, dword ptr [rbp-0x144], 0xFFFFFFFFA5555529
       mov      r8d, dword ptr [rbp-0x148]
       add      edx, r8d
       imul     edx, edx, 0xFFFFFFFFA5555529
       mov      r10d, dword ptr [rbp-0x14C]
       add      edx, r10d

G_M000_IG34:                ;; offset=0x052C
       mov      dword ptr [rbp-0xB4], edx
       xor      r10d, r10d
       mov      dword ptr [rbp-0xB8], r10d
       mov      r9, gword ptr [rbp-0x198]
       mov      r8, gword ptr [r9+0x08]
       mov      ecx, edx
       imul     rcx, qword ptr [r9+0x30]
       shr      rcx, 32
       inc      rcx
       mov      r10d, dword ptr [r8+0x08]
       imul     rcx, r10
       shr      rcx, 32
       cmp      ecx, dword ptr [r8+0x08]
       jae      G_M000_IG253
       mov      ecx, ecx
       lea      r8, bword ptr [r8+4*rcx+0x10]
       mov      bword ptr [rbp-0x1E0], r8
       mov      r10d, dword ptr [r8]
       dec      r10d
       cmp      gword ptr [rbp-0x1D8], 0
       jne      G_M000_IG225
       mov      r11, gword ptr [rbp-0x1D0]
       cmp      dword ptr [r11+0x08], r10d
       ja       G_M000_IG43

G_M000_IG35:                ;; offset=0x059E
       mov      r9, gword ptr [rbp-0x198]
       cmp      dword ptr [r9+0x40], 0
       jg       G_M000_IG226
       mov      r10d, dword ptr [r9+0x38]
       mov      dword ptr [rbp-0xC0], r10d
       cmp      dword ptr [r11+0x08], r10d
       je       G_M000_IG45

G_M000_IG36:                ;; offset=0x05C5
       mov      r10d, dword ptr [rbp-0xC0]
       lea      ecx, [r10+0x01]
       mov      dword ptr [r9+0x38], ecx
       mov      r11, gword ptr [r9+0x10]
       mov      rcx, r11

G_M000_IG37:                ;; offset=0x05DB
       cmp      r10d, dword ptr [rcx+0x08]
       jae      G_M000_IG253
       mov      dword ptr [rbp-0xC4], r10d
       mov      r11d, r10d
       shl      r11, 5
       lea      rcx, bword ptr [rcx+r11+0x10]
       mov      dword ptr [rcx+0x08], edx
       mov      r8, bword ptr [rbp-0x1E0]
       mov      edx, dword ptr [r8]
       dec      edx
       mov      dword ptr [rcx+0x0C], edx
       mov      r11d, dword ptr [rbp-0x144]
       mov      dword ptr [rcx+0x10], r11d
       mov      edx, dword ptr [rbp-0x148]
       mov      dword ptr [rcx+0x14], edx
       mov      r11d, dword ptr [rbp-0x14C]
       mov      dword ptr [rcx+0x18], r11d
       mov      rdx, rax
       call     CORINFO_HELP_ASSIGN_REF
       mov      edx, dword ptr [rbp-0xC4]
       inc      edx
       mov      rcx, bword ptr [rbp-0x1E0]
       mov      dword ptr [rcx], edx
       mov      rdx, gword ptr [rbp-0x198]
       inc      dword ptr [rdx+0x44]
       mov      byte  ptr [rbx+0x290], 1
       mov      edx, dword ptr [rbx+0x244]
       add      edx, 1
       jo       G_M000_IG254
       mov      dword ptr [rbx+0x244], edx
       jmp      G_M000_IG07

G_M000_IG38:                ;; offset=0x066D
       mov      rcx, 0x7FFA22DD4D30
       mov      bword ptr [rbp-0x218], rcx
       xor      r11d, r11d
       mov      dword ptr [rbp-0x18C], 72

G_M000_IG39:                ;; offset=0x068B
       mov      rcx, bword ptr [rbp-0x218]
       mov      ecx, dword ptr [rcx+r11]
       test     ecx, ecx
       jge      SHORT G_M000_IG41

G_M000_IG40:                ;; offset=0x069A
       add      r11, 4
       mov      ecx, dword ptr [rbp-0x18C]
       dec      ecx
       mov      dword ptr [rbp-0x18C], ecx
       jne      SHORT G_M000_IG39
       jmp      G_M000_IG215

G_M000_IG41:                ;; offset=0x06B3
       mov      r11d, ecx

G_M000_IG42:                ;; offset=0x06B6
       mov      dword ptr [rbp-0xC8], r11d
       movsxd   rdx, r11d
       mov      rcx, 0x7FF9E88DCC48
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x1E8], rax
       mov      edx, dword ptr [rbp-0xC8]
       mov      rcx, 0x7FF9E8D0C2D8
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x1F0], rax
       mov      r10, gword ptr [rbp-0x198]
       mov      dword ptr [r10+0x3C], -1
       mov      rax, -1
       mov      ecx, dword ptr [rbp-0xC8]
       xor      edx, edx
       div      rdx:rax, rcx
       inc      rax
       mov      qword ptr [r10+0x30], rax
       lea      rcx, bword ptr [r10+0x08]
       mov      rdx, gword ptr [rbp-0x1E8]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x198]
       lea      rcx, bword ptr [rax+0x10]
       mov      rdx, gword ptr [rbp-0x1F0]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x1A0]
       jmp      G_M000_IG33

G_M000_IG43:                ;; offset=0x0750
       mov      ecx, r10d
       shl      rcx, 5
       mov      gword ptr [rbp-0x1D0], r11
       lea      r10, bword ptr [r11+rcx+0x10]
       mov      bword ptr [rbp-0x228], r10
       cmp      dword ptr [r10+0x08], edx
       je       G_M000_IG222

G_M000_IG44:                ;; offset=0x0774
       mov      r10d, dword ptr [r10+0x0C]
       mov      ecx, dword ptr [rbp-0xB8]
       inc      ecx
       mov      r11, gword ptr [rbp-0x1D0]
       cmp      dword ptr [r11+0x08], ecx
       jb       G_M000_IG245
       cmp      dword ptr [r11+0x08], r10d
       mov      dword ptr [rbp-0xB8], ecx
       mov      edx, dword ptr [rbp-0xB4]
       ja       SHORT G_M000_IG43
       jmp      G_M000_IG35

G_M000_IG45:                ;; offset=0x07A8
       mov      ecx, dword ptr [r9+0x38]
       lea      r8d, [rcx+rcx]
       cmp      r8d, 0x7FFFFFC3
       ja       G_M000_IG227

G_M000_IG46:                ;; offset=0x07BD
       mov      ecx, r8d
       call     [System.Collections.HashHelpers:GetPrime(int):int]

G_M000_IG47:                ;; offset=0x07C6
       mov      dword ptr [rbp-0xE4], eax
       movsxd   rdx, eax
       mov      rcx, 0x7FF9E8D0C2D8
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x1F8], rax
       mov      r10, gword ptr [rbp-0x198]
       mov      r9d, dword ptr [r10+0x38]
       mov      dword ptr [rbp-0xE8], r9d
       mov      rcx, gword ptr [r10+0x10]
       mov      rdx, rcx
       mov      gword ptr [rbp-0x200], rdx
       test     rdx, rdx
       je       G_M000_IG235
       mov      rcx, qword ptr [rdx]
       cmp      rcx, qword ptr [rax]
       jne      G_M000_IG233

G_M000_IG48:                ;; offset=0x081A
       cmp      dword ptr [rcx+0x04], 24
       jne      G_M000_IG232
       cmp      r9d, dword ptr [rdx+0x08]
       ja       G_M000_IG231
       cmp      r9d, dword ptr [rax+0x08]
       ja       G_M000_IG230
       mov      r8d, r9d
       movzx    r11, word  ptr [rcx]
       imul     r8, r11
       add      rdx, 16
       lea      r11, bword ptr [rax+0x10]
       test     dword ptr [rcx], 0x1000000
       je       G_M000_IG56

G_M000_IG49:                ;; offset=0x0857
       cmp      r8, 0x4000
       ja       G_M000_IG234

G_M000_IG50:                ;; offset=0x0864
       mov      rcx, r11
       call     System.Buffer:BulkMoveWithWriteBarrierInternal(byref,byref,nuint)
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG229

G_M000_IG51:                ;; offset=0x0879
       mov      edx, dword ptr [rbp-0xE4]
       mov      rcx, 0x7FF9E88DCC48
       call     CORINFO_HELP_NEWARR_1_VC
       mov      rdx, rax
       mov      rax, gword ptr [rbp-0x198]
       lea      rcx, bword ptr [rax+0x08]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, -1
       mov      ecx, dword ptr [rbp-0xE4]
       xor      edx, edx
       div      rdx:rax, rcx
       inc      rax
       mov      r8, gword ptr [rbp-0x198]
       mov      qword ptr [r8+0x30], rax
       xor      ecx, ecx
       mov      edx, dword ptr [rbp-0xE8]
       test     edx, edx
       jle      G_M000_IG59

G_M000_IG52:                ;; offset=0x08D4
       mov      rax, gword ptr [rbp-0x1F8]
       cmp      dword ptr [rax+0x08], edx
       jl       G_M000_IG238

G_M000_IG53:                ;; offset=0x08E4
       mov      r10d, ecx
       shl      r10, 5
       cmp      dword ptr [rax+r10+0x1C], -1
       jl       SHORT G_M000_IG54
       mov      r9d, dword ptr [rax+r10+0x18]
       mov      r11, gword ptr [r8+0x08]
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      edx, dword ptr [r11+0x08]
       imul     rdx, r9
       shr      rdx, 32
       cmp      edx, dword ptr [r11+0x08]
       jae      G_M000_IG253
       mov      edx, edx
       lea      rdx, bword ptr [r11+4*rdx+0x10]
       mov      r11d, dword ptr [rdx]
       dec      r11d
       mov      dword ptr [rax+r10+0x1C], r11d
       lea      r10d, [rcx+0x01]
       mov      dword ptr [rdx], r10d

G_M000_IG54:                ;; offset=0x0937
       inc      ecx
       mov      r10d, dword ptr [rbp-0xE8]
       cmp      ecx, r10d
       jl       SHORT G_M000_IG53

G_M000_IG55:                ;; offset=0x0945
       lea      rcx, bword ptr [r8+0x10]
       mov      rdx, rax
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x198]
       mov      rcx, gword ptr [rax+0x08]
       mov      edx, dword ptr [rbp-0xB4]
       mov      r8d, edx
       imul     r8, qword ptr [rax+0x30]
       shr      r8, 32
       inc      r8
       mov      r10d, dword ptr [rcx+0x08]
       imul     r8, r10
       shr      r8, 32
       cmp      r8d, dword ptr [rcx+0x08]
       jae      G_M000_IG253
       mov      r8d, r8d
       lea      r8, bword ptr [rcx+4*r8+0x10]
       mov      bword ptr [rbp-0x1E0], r8
       mov      r9, rax
       mov      rax, gword ptr [rbp-0x1A0]
       jmp      G_M000_IG36

G_M000_IG56:                ;; offset=0x09A5
       cmp      r8, 25
       je       SHORT G_M000_IG58

G_M000_IG57:                ;; offset=0x09AB
       mov      rcx, r11
       call     [System.SpanHelpers:Memmove(byref,byref,nuint)]
       jmp      G_M000_IG51
       align    [0 bytes for IG74]

G_M000_IG58:                ;; offset=0x09B9
       vmovdqu  xmm0, xmmword ptr [rdx]
       vmovdqu  xmm1, xmmword ptr [rdx+0x09]
       vmovdqu  xmmword ptr [r11], xmm0
       vmovdqu  xmmword ptr [r11+0x09], xmm1
       jmp      G_M000_IG51

G_M000_IG59:                ;; offset=0x09D2
       mov      rax, gword ptr [rbp-0x1F8]
       jmp      G_M000_IG55

G_M000_IG60:                ;; offset=0x09DE
       xor      rdx, rdx
       jmp      G_M000_IG12

G_M000_IG61:                ;; offset=0x09E5
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      rcx, gword ptr [rbx+0x08]
       mov      edx, r15d
       and      edx, -16
       mov      eax, edi
       and      eax, -16
       mov      r8d, r14d
       and      r8d, -16
       cmp      byte  ptr [rcx], cl
       mov      dword ptr [rbp-0x170], edx
       mov      dword ptr [rbp-0x16C], eax
       mov      dword ptr [rbp-0x168], r8d
       lea      rdx, [rbp-0x170]
       call     [System.Collections.Generic.Dictionary`2[SpatialLab.Smoke.Site,System.__Canon]:FindValue(SpatialLab.Smoke.Site):byref:this]
       test     rax, rax
       je       G_M000_IG67

G_M000_IG62:                ;; offset=0x0A2F
       mov      rcx, gword ptr [rax]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG65

G_M000_IG63:                ;; offset=0x0A3D
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG241
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, r13d
       sub      r11d, eax
       jo       G_M000_IG254
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, r12d
       sub      eax, r10d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      edx, dword ptr [rbp-0x12C]
       mov      eax, edx
       sub      eax, r9d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       imul     edx, eax, 4
       jo       G_M000_IG254
       add      edx, r10d
       jo       G_M000_IG254
       imul     edx, edx, 4
       jo       G_M000_IG254
       add      edx, r11d
       jo       G_M000_IG254

G_M000_IG64:                ;; offset=0x0ACC
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG253
       mov      edx, edx
       mov      rcx, gword ptr [r8+8*rdx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG63

G_M000_IG65:                ;; offset=0x0AE8
       mov      rdx, rcx

G_M000_IG66:                ;; offset=0x0AEB
       jmp      G_M000_IG13

G_M000_IG67:                ;; offset=0x0AF0
       xor      rdx, rdx
       jmp      SHORT G_M000_IG66

G_M000_IG68:                ;; offset=0x0AF4
       mov      r13d, -4
       jmp      SHORT G_M000_IG70

G_M000_IG69:                ;; offset=0x0AFC
       mov      r13d, dword ptr [rbp+0x284]
       add      r13d, 4
       cmp      r13d, 4
       mov      r15d, dword ptr [rbp-0x15C]
       jg       G_M000_IG16

G_M000_IG70:                ;; offset=0x0B18
       mov      r12d, -4
       mov      dword ptr [rbp+0x284], r13d
       mov      eax, r15d
       add      eax, r13d
       jo       G_M000_IG254
       mov      dword ptr [rbp-0x184], eax
       jmp      SHORT G_M000_IG72

G_M000_IG71:                ;; offset=0x0B39
       add      r12d, 4
       cmp      r12d, 4
       jg       SHORT G_M000_IG69

G_M000_IG72:                ;; offset=0x0B43
       mov      r8d, -4
       mov      r10d, edi
       add      r10d, r12d
       jo       G_M000_IG254
       mov      dword ptr [rbp-0x188], r10d
       jmp      G_M000_IG81

G_M000_IG73:                ;; offset=0x0B61
       mov      rcx, gword ptr [rax]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG76

G_M000_IG74:                ;; offset=0x0B6F
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG242
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, r15d
       sub      r11d, eax
       jo       G_M000_IG254
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, r13d
       sub      eax, r10d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      edx, dword ptr [rbp-0x158]
       mov      eax, edx
       sub      eax, r9d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       imul     ecx, eax, 4
       jo       G_M000_IG254
       add      ecx, r10d
       jo       G_M000_IG254
       imul     ecx, ecx, 4
       jo       G_M000_IG254
       add      ecx, r11d
       jo       G_M000_IG254

G_M000_IG75:                ;; offset=0x0BFE
       cmp      ecx, dword ptr [r8+0x08]
       jae      G_M000_IG253
       mov      ecx, ecx
       mov      rcx, gword ptr [r8+8*rcx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG74

G_M000_IG76:                ;; offset=0x0C1A
       mov      rdx, rcx

G_M000_IG77:                ;; offset=0x0C1D
       test     rdx, rdx
       je       SHORT G_M000_IG80
       cmp      byte  ptr [rdx+0x55], 0
       jne      SHORT G_M000_IG80

G_M000_IG78:                ;; offset=0x0C28
       cmp      dword ptr [rdx+0x50], 1
       jg       G_M000_IG83

G_M000_IG79:                ;; offset=0x0C32
       mov      byte  ptr [rdx+0x59], 1

G_M000_IG80:                ;; offset=0x0C36
       mov      r15d, dword ptr [rbp+0x27C]
       add      r15d, 4
       cmp      r15d, 4
       mov      r8d, r15d
       mov      eax, dword ptr [rbp-0x184]
       mov      r10d, dword ptr [rbp-0x188]
       jg       G_M000_IG71

G_M000_IG81:                ;; offset=0x0C5B
       mov      r9d, eax
       mov      r11d, r10d
       mov      dword ptr [rbp+0x27C], r8d
       mov      ecx, r14d
       add      ecx, r8d
       jo       G_M000_IG254
       mov      dword ptr [rbp-0x150], r9d
       mov      dword ptr [rbp-0x154], r11d
       mov      dword ptr [rbp-0x158], ecx
       mov      edx, r9d
       and      edx, -16
       mov      r13d, r11d
       and      r13d, -16
       mov      r15d, ecx
       and      r15d, -16
       mov      dword ptr [rbp-0x170], edx
       mov      dword ptr [rbp-0x16C], r13d
       mov      dword ptr [rbp-0x168], r15d
       lea      rdx, [rbp-0x170]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rcx, gword ptr [rbx+0x08]
       mov      r15d, dword ptr [rbp-0x150]
       mov      edx, r15d
       and      edx, -16
       mov      r13d, dword ptr [rbp-0x154]
       mov      eax, r13d
       and      eax, -16
       mov      r8d, dword ptr [rbp-0x158]
       mov      r10d, r8d
       and      r10d, -16
       cmp      byte  ptr [rcx], cl
       mov      dword ptr [rbp-0x170], edx
       mov      dword ptr [rbp-0x16C], eax
       mov      dword ptr [rbp-0x168], r10d
       lea      rdx, [rbp-0x170]
       call     [System.Collections.Generic.Dictionary`2[SpatialLab.Smoke.Site,System.__Canon]:FindValue(SpatialLab.Smoke.Site):byref:this]
       test     rax, rax
       jne      G_M000_IG73

G_M000_IG82:                ;; offset=0x0D17
       xor      rdx, rdx
       jmp      G_M000_IG77
       align    [0 bytes for IG85]

G_M000_IG83:                ;; offset=0x0D1E
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      edx, r15d
       mov      ecx, r13d
       mov      eax, dword ptr [rbp-0x158]
       mov      r8d, eax
       mov      r10, gword ptr [rbx+0x08]
       and      edx, -16
       and      ecx, -16
       and      r8d, -16
       cmp      byte  ptr [r10], r10b
       mov      dword ptr [rbp-0x170], edx
       mov      dword ptr [rbp-0x16C], ecx
       mov      dword ptr [rbp-0x168], r8d
       lea      rdx, [rbp-0x170]
       mov      rcx, r10
       call     [System.Collections.Generic.Dictionary`2[SpatialLab.Smoke.Site,System.__Canon]:FindValue(SpatialLab.Smoke.Site):byref:this]
       test     rax, rax
       je       G_M000_IG89

G_M000_IG84:                ;; offset=0x0D73
       mov      rcx, gword ptr [rax]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG87

G_M000_IG85:                ;; offset=0x0D81
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG243
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, r15d
       sub      r11d, eax
       jo       G_M000_IG254
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, r13d
       sub      eax, r10d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      edx, dword ptr [rbp-0x158]
       mov      eax, edx
       sub      eax, r9d
       jo       G_M000_IG254
       cdq
       idiv     edx:eax, ecx
       imul     ecx, eax, 4
       jo       G_M000_IG254
       add      ecx, r10d
       jo       G_M000_IG254
       imul     ecx, ecx, 4
       jo       G_M000_IG254
       add      ecx, r11d
       jo       G_M000_IG254

G_M000_IG86:                ;; offset=0x0E10
       cmp      ecx, dword ptr [r8+0x08]
       jae      G_M000_IG253
       mov      ecx, ecx
       mov      rcx, gword ptr [r8+8*rcx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG85

G_M000_IG87:                ;; offset=0x0E2C
       mov      rdx, rcx

G_M000_IG88:                ;; offset=0x0E2F
       jmp      G_M000_IG78

G_M000_IG89:                ;; offset=0x0E34
       xor      rdx, rdx
       jmp      SHORT G_M000_IG88
       align    [0 bytes for IG95]

G_M000_IG90:                ;; offset=0x0E38
       cmp      dword ptr [rbx+0x274], 16
       jg       G_M000_IG99

G_M000_IG91:                ;; offset=0x0E45
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r15d, r15d

G_M000_IG92:                ;; offset=0x0E51
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      gword ptr [rbp+0x300], rbx
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG106

G_M000_IG93:                ;; offset=0x0E6E
       xor      r13d, r13d

G_M000_IG94:                ;; offset=0x0E71
       mov      rbx, gword ptr [rbp+0x300]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edx, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG95:                ;; offset=0x0E82
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG108

G_M000_IG96:                ;; offset=0x0E8C
       mov      rdx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rdx+0x08]
       jae      G_M000_IG253
       mov      ecx, r14d
       mov      rdx, gword ptr [rdx+8*rcx+0x10]
       mov      r12, rdx
       inc      r14d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      edx, edx
       mov      qword ptr [r12+0x48], rdx

G_M000_IG97:                ;; offset=0x0EC4
       mov      qword ptr [r12+0x40], rdx

G_M000_IG98:                ;; offset=0x0EC9
       mov      qword ptr [r12+0x38], rdx
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG95

G_M000_IG99:                ;; offset=0x0EDE
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      G_M000_IG103

G_M000_IG100:                ;; offset=0x0EF6
       lea      r13, bword ptr [r15+0x5C]
       mov      rcx, r13
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp+0x258]
       xor      r8d, r8d
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x90]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x90]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rcx, r13
       lea      rdx, [rbp+0x258]
       xor      r8d, r8d
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0xA0]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xA0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rcx, r13
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp+0x258]
       mov      r8d, 1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x90]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x90]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rcx, r13
       lea      rdx, [rbp+0x258]
       mov      r8d, 1
       mov      r9d, -1

G_M000_IG101:                ;; offset=0x0FD8
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0xA0]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xA0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rcx, r13
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp+0x258]
       mov      r8d, 2
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x90]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x90]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rcx, r13
       lea      rdx, [rbp+0x258]
       mov      r8d, 2
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0xA0]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xA0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]

G_M000_IG102:                ;; offset=0x1092
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG210

G_M000_IG103:                ;; offset=0x109B
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG91

G_M000_IG104:                ;; offset=0x10A5
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG253
       mov      r9d, r14d
       mov      r15, gword ptr [rcx+8*r9+0x10]
       inc      r14d
       vmovsd   xmm0, qword ptr [r15+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG100
       jne      G_M000_IG100

G_M000_IG105:                ;; offset=0x10D8
       cmp      byte  ptr [r15+0x59], 0
       je       SHORT G_M000_IG102
       jmp      G_M000_IG100

G_M000_IG106:                ;; offset=0x10E4
       lea      rcx, [rbp-0xF8]
       mov      rax, 0x7FFA95945F50

G_M000_IG107:                ;; offset=0x10F5
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0xF8]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       G_M000_IG94
       jmp      G_M000_IG248

G_M000_IG108:                ;; offset=0x1110
       xor      edx, edx
       mov      qword ptr [rbx+0x130], rdx

G_M000_IG109:                ;; offset=0x1119
       mov      qword ptr [rbx+0x128], rdx

G_M000_IG110:                ;; offset=0x1120
       mov      qword ptr [rbx+0x120], rdx

G_M000_IG111:                ;; offset=0x1127
       mov      qword ptr [rbx+0x118], rdx

G_M000_IG112:                ;; offset=0x112E
       mov      qword ptr [rbx+0x110], rdx

G_M000_IG113:                ;; offset=0x1135
       mov      qword ptr [rbx+0x108], rdx

G_M000_IG114:                ;; offset=0x113C
       mov      qword ptr [rbx+0x100], rdx

G_M000_IG115:                ;; offset=0x1143
       mov      qword ptr [rbx+0xF8], rdx
       mov      rdx, qword ptr [rbx+0x1C8]
       mov      rcx, gword ptr [rbx+0x28]
       mov      ecx, dword ptr [rcx+0x10]
       add      ecx, dword ptr [rbx+0x254]
       jo       G_M000_IG254
       movsxd   rcx, ecx
       add      rdx, rcx
       jo       G_M000_IG254
       mov      qword ptr [rbx+0x1C8], rdx
       xor      edx, edx
       mov      qword ptr [rbp+0x248], rdx
       cmp      dword ptr [rbx+0x250], 1
       je       G_M000_IG178

G_M000_IG116:                ;; offset=0x118D
       mov      rsi, gword ptr [rbx+0x28]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      G_M000_IG151

G_M000_IG117:                ;; offset=0x119C
       vmovsd   xmm1, qword ptr [reloc @RWD00]

G_M000_IG118:                ;; offset=0x11A4
       vmulsd   xmm0, xmm0, xmm1
       vmulsd   xmm8, xmm0, xmm7

G_M000_IG119:                ;; offset=0x11AC
       vmulsd   xmm8, xmm8, xmm6
       mov      r10d, dword ptr [rbp-0x160]
       test     r10d, r10d
       mov      r10d, dword ptr [rbp-0x160]
       je       SHORT G_M000_IG129

G_M000_IG120:                ;; offset=0x11C3
       cmp      byte  ptr [rbx+0x295], 0
       je       SHORT G_M000_IG129

G_M000_IG121:                ;; offset=0x11CC
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG122
       je       SHORT G_M000_IG129

G_M000_IG122:                ;; offset=0x11D8
       mov      r11d, dword ptr [r12+0x5C]
       mov      r8d, dword ptr [rax+0x5C]
       cmp      r11d, r8d
       jl       G_M000_IG165

G_M000_IG123:                ;; offset=0x11EA
       mov      r8d, dword ptr [rax+0x60]
       mov      dword ptr [rbp-0x100], r8d
       mov      r9d, dword ptr [r12+0x64]
       mov      edx, dword ptr [rax+0x64]
       cmp      r9d, edx
       jl       G_M000_IG166

G_M000_IG124:                ;; offset=0x1206
       mov      edx, dword ptr [r12+0x50]
       mov      ecx, dword ptr [rax+0x50]
       cmp      edx, ecx
       jg       G_M000_IG167

G_M000_IG125:                ;; offset=0x1216
       mov      rax, gword ptr [rbp-0x220]

G_M000_IG126:                ;; offset=0x121D
       cmp      gword ptr [rbx+0x80], 0
       jne      G_M000_IG168

G_M000_IG127:                ;; offset=0x122B
       vxorps   xmm9, xmm9, xmm9

G_M000_IG128:                ;; offset=0x1230
       vmulsd   xmm0, xmm9, xmm6
       vmulsd   xmm0, xmm0, xmm7
       vaddsd   xmm8, xmm8, xmm0

G_M000_IG129:                ;; offset=0x123C
       cmp      gword ptr [rbx+0x80], 0
       jne      SHORT G_M000_IG131

G_M000_IG130:                ;; offset=0x1246
       movzx    rcx, byte  ptr [rbx+0x2F0]
       test     ecx, ecx
       je       G_M000_IG169

G_M000_IG131:                ;; offset=0x1255
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm8
       mov      rcx, rbx
       mov      rdx, r12
       mov      r8, rax
       mov      r9d, r10d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm8, xmm0

G_M000_IG132:                ;; offset=0x1277
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG147

G_M000_IG133:                ;; offset=0x1284
       vmovsd   xmm0, qword ptr [r12+0x30]
       mov      rcx, gword ptr [rbp-0x220]
       vmovsd   xmm1, qword ptr [rcx+0x30]
       vsubsd   xmm2, xmm0, xmm1
       vandps   xmm2, xmm2, xmmword ptr [reloc @RWD08]
       vucomisd xmm2, qword ptr [reloc @RWD24]
       jbe      G_M000_IG176

G_M000_IG134:                ;; offset=0x12B1
       movzx    rax, byte  ptr [r12+0x58]
       cmp      byte  ptr [r12+0x5B], 0
       jne      SHORT G_M000_IG136

G_M000_IG135:                ;; offset=0x12BF
       cmp      byte  ptr [r12+0x54], 0
       je       G_M000_IG170

G_M000_IG136:                ;; offset=0x12CB
       mov      r10d, dword ptr [rbp-0x160]
       test     r10d, r10d
       jne      G_M000_IG172

G_M000_IG137:                ;; offset=0x12DB
       cmp      byte  ptr [r12+0x54], 0
       jne      G_M000_IG171

G_M000_IG138:                ;; offset=0x12E7
       vmovsd   xmm3, qword ptr [reloc @RWD32]

G_M000_IG139:                ;; offset=0x12EF
       vmovaps  xmm4, xmm0
       vmovaps  xmm5, xmm1
       vrangesd xmm16, xmm4, xmm5, 5
       vfixupimmsd xmm4, xmm5, qword ptr [reloc @RWD40], 0
       vfixupimmsd xmm16, xmm4, qword ptr [reloc @RWD40], 0
       vmulsd   xmm4, xmm16, qword ptr [reloc @RWD48]
       vaddsd   xmm3, xmm4, xmm3
       vucomisd xmm2, xmm3
       seta     dl
       movzx    rdx, dl

G_M000_IG140:                ;; offset=0x132C
       or       eax, edx
       mov      byte  ptr [r12+0x58], al
       movzx    rax, byte  ptr [rcx+0x58]
       cmp      byte  ptr [rcx+0x5B], 0
       jne      SHORT G_M000_IG142

G_M000_IG141:                ;; offset=0x133D
       cmp      byte  ptr [rcx+0x54], 0
       je       G_M000_IG173

G_M000_IG142:                ;; offset=0x1347
       test     r10d, r10d
       jne      G_M000_IG175

G_M000_IG143:                ;; offset=0x1350
       vsubsd   xmm2, xmm1, xmm0
       vandps   xmm2, xmm2, xmmword ptr [reloc @RWD56]
       cmp      byte  ptr [rcx+0x54], 0
       jne      G_M000_IG174

G_M000_IG144:                ;; offset=0x1366
       vmovsd   xmm3, qword ptr [reloc @RWD32]

G_M000_IG145:                ;; offset=0x136E
       vrangesd xmm4, xmm1, xmm0, 5
       vfixupimmsd xmm1, xmm0, qword ptr [reloc @RWD40], 0
       vfixupimmsd xmm4, xmm1, qword ptr [reloc @RWD40], 0
       vmulsd   xmm0, xmm4, qword ptr [reloc @RWD48]
       vaddsd   xmm0, xmm0, xmm3
       vucomisd xmm2, xmm0
       seta     dl
       movzx    rdx, dl

G_M000_IG146:                ;; offset=0x13A1
       or       eax, edx
       mov      byte  ptr [rcx+0x58], al

G_M000_IG147:                ;; offset=0x13A6
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm8, xmm0
       jp       SHORT G_M000_IG148
       je       G_M000_IG150

G_M000_IG148:                ;; offset=0x13B6
       mov      rax, qword ptr [rbp+0x248]
       add      rax, 1
       jo       G_M000_IG254
       mov      qword ptr [rbp+0x248], rax
       vmovsd   xmm0, qword ptr [r12+0x38]
       vsubsd   xmm0, xmm0, xmm8
       vmovsd   qword ptr [r12+0x38], xmm0
       mov      rcx, gword ptr [rbp-0x220]
       vaddsd   xmm0, xmm8, qword ptr [rcx+0x38]
       vmovsd   qword ptr [rcx+0x38], xmm0
       mov      byte  ptr [rcx+0x57], 1
       mov      byte  ptr [r12+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm8, xmm0
       ja       G_M000_IG177

G_M000_IG149:                ;; offset=0x140A
       vandps   xmm0, xmm8, xmmword ptr [reloc @RWD72]
       vaddsd   xmm0, xmm0, qword ptr [r12+0x40]
       vmovsd   qword ptr [r12+0x40], xmm0
       vmovsd   xmm0, qword ptr [r12+0x48]
       vmovsd   xmm1, qword ptr [r12+0x10]
       vandps   xmm8, xmm8, xmmword ptr [reloc @RWD88]
       vmulsd   xmm2, xmm6, qword ptr [reloc @RWD104]
       vdivsd   xmm1, xmm1, xmm2
       vmovddup xmm2, qword ptr [reloc @RWD112]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm8, xmm1
       vrangesd xmm2, xmm0, xmm1, 5
       vfixupimmsd xmm0, xmm1, qword ptr [reloc @RWD40], 0
       vfixupimmsd xmm2, xmm0, qword ptr [reloc @RWD40], 0
       vmovsd   qword ptr [r12+0x48], xmm2

G_M000_IG150:                ;; offset=0x1476
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG210

G_M000_IG151:                ;; offset=0x147F
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG182

G_M000_IG152:                ;; offset=0x1489
       mov      rdx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rdx+0x08]
       jae      G_M000_IG253
       lea      rcx, [r14+4*r14]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       mov      r12, gword ptr [rdx]
       mov      rax, gword ptr [rdx+0x08]
       mov      gword ptr [rbp-0x220], rax
       vmovsd   xmm6, qword ptr [rdx+0x10]
       vmovsd   xmm0, qword ptr [rdx+0x18]
       movzx    r10, byte  ptr [rdx+0x20]
       mov      dword ptr [rbp-0x160], r10d
       inc      r14d
       vmovsd   xmm1, qword ptr [r12+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG154
       jne      SHORT G_M000_IG154

G_M000_IG153:                ;; offset=0x14DA
       vmovsd   xmm1, qword ptr [rax+0x28]
       vxorps   xmm2, xmm2, xmm2
       vucomisd xmm1, xmm2
       jp       SHORT G_M000_IG154
       je       SHORT G_M000_IG150

G_M000_IG154:                ;; offset=0x14EB
       vmovsd   xmm1, qword ptr [r12+0x30]
       vsubsd   xmm2, xmm1, qword ptr [rax+0x30]
       vdivsd   xmm7, xmm2, xmm0
       test     r10d, r10d
       jne      SHORT G_M000_IG158

G_M000_IG155:                ;; offset=0x1500
       vmovsd   xmm0, qword ptr [rbx+0x1E0]
       cmp      byte  ptr [r12+0x56], 0
       jne      G_M000_IG117

G_M000_IG156:                ;; offset=0x1513
       cmp      byte  ptr [rax+0x56], 0
       jne      G_M000_IG117

G_M000_IG157:                ;; offset=0x151D
       vaddsd   xmm1, xmm1, qword ptr [rax+0x30]
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD120]
       vmovddup xmm2, qword ptr [reloc @RWD112]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD48]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD128]
       mov      rax, gword ptr [rbp-0x220]
       jmp      G_M000_IG118

G_M000_IG158:                ;; offset=0x1552
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm1, xmm0
       jp       SHORT G_M000_IG159
       je       G_M000_IG164

G_M000_IG159:                ;; offset=0x1562
       mov      edx, dword ptr [r12+0x5C]
       mov      ecx, dword ptr [r12+0x60]
       mov      r8d, dword ptr [r12+0x64]
       mov      r9d, dword ptr [r12+0x50]
       cmp      byte  ptr [r12+0x54], 0
       jne      SHORT G_M000_IG163

G_M000_IG160:                ;; offset=0x157E
       mov      r11d, dword ptr [r12+0x50]

G_M000_IG161:                ;; offset=0x1583
       mov      dword ptr [rbp-0x170], edx
       mov      dword ptr [rbp-0x16C], ecx
       mov      dword ptr [rbp-0x168], r8d
       lea      rdx, [rbp-0x170]
       mov      rcx, rbx
       mov      r8d, r9d
       mov      r9d, r11d
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]

G_M000_IG162:                ;; offset=0x15AC
       vmulsd   xmm0, xmm0, qword ptr [r12+0x30]
       mov      rax, gword ptr [rbp-0x220]
       vmovsd   xmm1, qword ptr [rax+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD136]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD112]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm7, qword ptr [reloc @RWD144]
       vaddsd   xmm8, xmm0, xmm1
       jmp      G_M000_IG119

G_M000_IG163:                ;; offset=0x15E4
       mov      r11d, 1
       jmp      SHORT G_M000_IG161

G_M000_IG164:                ;; offset=0x15EC
       vmovsd   xmm0, qword ptr [rbx+0x1D8]
       jmp      SHORT G_M000_IG162

G_M000_IG165:                ;; offset=0x15F5
       mov      r11d, r8d
       jmp      G_M000_IG123

G_M000_IG166:                ;; offset=0x15FD
       mov      r9d, edx
       jmp      G_M000_IG124

G_M000_IG167:                ;; offset=0x1605
       mov      rax, gword ptr [rbp-0x220]
       mov      dword ptr [rbp-0x108], ecx
       mov      edx, dword ptr [rbp-0x108]
       jmp      G_M000_IG126

G_M000_IG168:                ;; offset=0x161D
       mov      dword ptr [rbp-0x108], edx
       mov      rcx, qword ptr [rbx+0x208]
       add      rcx, 2
       jo       G_M000_IG254
       mov      qword ptr [rbx+0x208], rcx
       mov      rcx, gword ptr [rbx+0x80]
       mov      dword ptr [rbp-0xFC], r11d
       mov      dword ptr [rbp-0x170], r11d
       mov      dword ptr [rbp-0x16C], r8d
       mov      dword ptr [rbp-0x104], r9d
       mov      dword ptr [rbp-0x168], r9d
       mov      dword ptr [rsp+0x20], 1
       lea      rdx, [rbp-0x170]
       mov      qword ptr [rbp-0x238], rdx
       mov      r9d, dword ptr [rbp-0x108]
       xor      r8d, r8d
       mov      rdx, qword ptr [rcx]
       mov      rdx, qword ptr [rdx+0x40]
       mov      qword ptr [rbp-0x240], rdx
       mov      rdx, qword ptr [rbp-0x238]
       mov      r11, qword ptr [rbp-0x240]
       call     [r11+0x20]SpatialLab.Smoke.SmokeDrift:Normal(SpatialLab.Smoke.Site,int,int,int):double:this
       vmovsd   qword ptr [rbp-0x110], xmm0
       mov      rcx, gword ptr [rbx+0x80]
       mov      edx, dword ptr [rbp-0x100]
       add      edx, -1
       jo       G_M000_IG254
       mov      r9d, dword ptr [rbp-0xFC]
       mov      dword ptr [rbp-0x170], r9d
       mov      dword ptr [rbp-0x16C], edx
       mov      edx, dword ptr [rbp-0x104]
       mov      dword ptr [rbp-0x168], edx
       mov      dword ptr [rsp+0x20], 1
       lea      rdx, [rbp-0x170]
       mov      r9d, dword ptr [rbp-0x108]
       xor      r8d, r8d
       mov      rax, qword ptr [rcx]
       mov      rax, qword ptr [rax+0x40]
       call     [rax+0x20]SpatialLab.Smoke.SmokeDrift:Normal(SpatialLab.Smoke.Site,int,int,int):double:this
       vmovsd   xmm1, qword ptr [rbp-0x110]
       vsubsd   xmm0, xmm1, xmm0
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD152]
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD168]
       vmovddup xmm1, qword ptr [reloc @RWD176]
       vminsd   xmm9, xmm1, xmm0
       mov      rax, gword ptr [rbp-0x220]
       mov      r10d, dword ptr [rbp-0x160]
       jmp      G_M000_IG128

G_M000_IG169:                ;; offset=0x173F
       jmp      G_M000_IG132

G_M000_IG170:                ;; offset=0x1744
       mov      edx, 1
       mov      r10d, dword ptr [rbp-0x160]
       jmp      G_M000_IG140

G_M000_IG171:                ;; offset=0x1755
       vmovsd   xmm3, qword ptr [reloc @RWD24]
       jmp      G_M000_IG139

G_M000_IG172:                ;; offset=0x1762
       xor      edx, edx
       jmp      G_M000_IG140

G_M000_IG173:                ;; offset=0x1769
       mov      edx, 1
       jmp      G_M000_IG146

G_M000_IG174:                ;; offset=0x1773
       vmovsd   xmm3, qword ptr [reloc @RWD24]
       jmp      G_M000_IG145

G_M000_IG175:                ;; offset=0x1780
       xor      edx, edx
       jmp      G_M000_IG146

G_M000_IG176:                ;; offset=0x1787
       jmp      G_M000_IG147

G_M000_IG177:                ;; offset=0x178C
       mov      r12, rcx
       jmp      G_M000_IG149

G_M000_IG178:                ;; offset=0x1794
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      dword ptr [rsi+0x18], -2
       mov      rcx, qword ptr GS:[0x0058]
       mov      rcx, qword ptr [rcx+0x40]
       add      rcx, 608
       mov      ecx, dword ptr [rcx+0x10]
       mov      dword ptr [rsi+0x1C], ecx
       lea      rcx, bword ptr [rsi+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, rsi
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp+0x220], rax

G_M000_IG179:                ;; offset=0x17E3
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0290
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG181

G_M000_IG180:                ;; offset=0x17FB
       lea      rdx, [rbp+0x1F8]
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0298
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1F8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG179

G_M000_IG181:                ;; offset=0x182F
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E02A0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG182:                ;; offset=0x1843
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG185

G_M000_IG183:                ;; offset=0x184C
       mov      gword ptr [rbp+0x300], rbx
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 3
       jbe      G_M000_IG253
       add      rsi, 40
       mov      bword ptr [rbp-0x208], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0x118]
       mov      rax, 0x7FFA95945F50

G_M000_IG184:                ;; offset=0x1883
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x118]
       sub      rax, r13
       jo       G_M000_IG254
       add      rax, rdi
       jo       G_M000_IG254
       mov      rsi, bword ptr [rbp-0x208]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG249
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG185:                ;; offset=0x18BC
       mov      gword ptr [rbp+0x300], rbx
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG208

G_M000_IG186:                ;; offset=0x18D0
       xor      r13d, r13d

G_M000_IG187:                ;; offset=0x18D3
       mov      rbx, gword ptr [rbp+0x300]
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG189

G_M000_IG188:                ;; offset=0x18EF
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG189:                ;; offset=0x18FB
       cmp      dword ptr [rbx+0x27C], 2
       jne      SHORT G_M000_IG197

G_M000_IG190:                ;; offset=0x1904
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG192

G_M000_IG191:                ;; offset=0x1910
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG210

G_M000_IG192:                ;; offset=0x1919
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG197

G_M000_IG193:                ;; offset=0x191F
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG253
       mov      eax, r14d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG191

G_M000_IG194:                ;; offset=0x1940
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG191

G_M000_IG195:                ;; offset=0x194D
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       jbe      G_M000_IG251

G_M000_IG196:                ;; offset=0x1964
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG191

G_M000_IG197:                ;; offset=0x197D
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG200

G_M000_IG198:                ;; offset=0x1986
       mov      gword ptr [rbp+0x300], rbx
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 2
       jbe      G_M000_IG253
       add      rsi, 32
       mov      bword ptr [rbp-0x210], rsi
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0x128]
       mov      rax, 0x7FFA95945F50

G_M000_IG199:                ;; offset=0x19BD
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rax, qword ptr [rbp-0x128]
       sub      rax, r13
       jo       G_M000_IG254
       add      rax, rdi
       jo       G_M000_IG254
       mov      rsi, bword ptr [rbp-0x210]
       mov      qword ptr [rsi], rax
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG252
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG200:                ;; offset=0x19F6
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       jne      SHORT G_M000_IG203

G_M000_IG201:                ;; offset=0x1A00
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp+0x248]
       jo       G_M000_IG254
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG202:                ;; offset=0x1A1B
       vmovaps  xmm6, xmmword ptr [rsp+0x220]
       vmovaps  xmm7, xmmword ptr [rsp+0x210]
       vmovaps  xmm8, xmmword ptr [rsp+0x200]
       vmovaps  xmm9, xmmword ptr [rsp+0x1F0]
       add      rsp, 0x528
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG203:                ;; offset=0x1A4F
       cmp      r15d, 2
       je       SHORT G_M000_IG201

G_M000_IG204:                ;; offset=0x1A55
       mov      rsi, gword ptr [rbx+0x20]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG205:                ;; offset=0x1A5F
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG207

G_M000_IG206:                ;; offset=0x1A65
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG253
       mov      edx, r14d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r14d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG205
       jmp      SHORT G_M000_IG210

G_M000_IG207:                ;; offset=0x1A91
       add      r15d, 1
       jo       G_M000_IG254
       jmp      G_M000_IG92

G_M000_IG208:                ;; offset=0x1AA0
       lea      rcx, [rbp-0x120]
       mov      rax, 0x7FFA95945F50

G_M000_IG209:                ;; offset=0x1AB1
       call     rax ; Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0x120]
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       je       G_M000_IG187
       jmp      G_M000_IG250

G_M000_IG210:                ;; offset=0x1ACC
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG211:                ;; offset=0x1AD3
       mov      dword ptr [rbp-0x170], r8d
       mov      dword ptr [rbp-0x16C], r10d
       mov      dword ptr [rbp-0x168], r9d
       lea      rdx, [rbp-0x170]
       mov      r11, 0x7FF9E87E02A8
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0xA4], eax
       mov      r8, gword ptr [rbp-0x1A8]
       mov      rdx, gword ptr [r8+0x08]
       mov      ecx, eax
       imul     rcx, qword ptr [r8+0x30]
       shr      rcx, 32
       inc      rcx
       mov      r11d, dword ptr [rdx+0x08]
       imul     rcx, r11
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG253
       mov      ecx, ecx
       lea      rdx, bword ptr [rdx+4*rcx+0x10]
       mov      edx, dword ptr [rdx]
       mov      r10, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x1C0], r10
       xor      r9d, r9d
       mov      dword ptr [rbp-0xA8], r9d
       dec      edx

G_M000_IG212:                ;; offset=0x1B50
       cmp      dword ptr [r10+0x08], edx
       jbe      G_M000_IG214
       mov      r8d, edx
       shl      r8, 5
       lea      rdx, bword ptr [r10+r8+0x10]
       mov      r11, rdx
       cmp      dword ptr [r11+0x08], eax
       jne      SHORT G_M000_IG213
       mov      bword ptr [rbp-0x1B0], r11
       mov      r8, qword ptr [r11+0x10]
       mov      qword ptr [rbp-0x170], r8
       mov      r8d, dword ptr [r11+0x18]
       mov      dword ptr [rbp-0x168], r8d
       mov      ecx, dword ptr [rbp-0x130]
       mov      dword ptr [rbp-0x180], ecx
       mov      edx, dword ptr [rbp-0x134]
       mov      dword ptr [rbp-0x17C], edx
       mov      r8d, dword ptr [rbp-0x138]
       mov      dword ptr [rbp-0x178], r8d
       lea      r8, [rbp-0x180]
       lea      rdx, [rbp-0x170]
       mov      rcx, gword ptr [rbp-0x1B8]
       mov      r11, 0x7FF9E87E02B0
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       mov      r11, bword ptr [rbp-0x1B0]
       jne      G_M000_IG07

G_M000_IG213:                ;; offset=0x1BE3
       mov      edx, dword ptr [r11+0x0C]
       mov      r9d, dword ptr [rbp-0xA8]
       inc      r9d
       mov      r10, gword ptr [rbp-0x1C0]
       cmp      dword ptr [r10+0x08], r9d
       mov      dword ptr [rbp-0xA8], r9d
       mov      eax, dword ptr [rbp-0xA4]
       jae      G_M000_IG212
       jmp      G_M000_IG245

G_M000_IG214:                ;; offset=0x1C14
       mov      r8d, dword ptr [rbp-0x130]
       mov      r9d, dword ptr [rbp-0x138]
       mov      r10d, dword ptr [rbp-0x134]
       jmp      G_M000_IG32

G_M000_IG215:                ;; offset=0x1C2E
       mov      r11d, 1
       jmp      SHORT G_M000_IG218

G_M000_IG216:                ;; offset=0x1C36
       mov      dword ptr [rbp-0xCC], r11d
       mov      ecx, r11d
       call     [System.Collections.HashHelpers:IsPrime(int):bool]
       test     eax, eax
       je       SHORT G_M000_IG217
       mov      ecx, dword ptr [rbp-0xCC]
       lea      r8d, [rcx-0x01]
       mov      edx, 0x288DF0CB
       mov      eax, edx
       imul     edx:eax, r8d
       mov      eax, edx
       shr      eax, 31
       sar      edx, 4
       add      edx, eax
       imul     edx, edx, 101
       sub      r8d, edx
       mov      dword ptr [rbp-0xCC], ecx
       jne      SHORT G_M000_IG219

G_M000_IG217:                ;; offset=0x1C76
       mov      ecx, dword ptr [rbp-0xCC]
       add      ecx, 2
       mov      r11d, ecx
       mov      rax, gword ptr [rbp-0x1A0]

G_M000_IG218:                ;; offset=0x1C89
       cmp      r11d, 0x7FFFFFFF
       jl       SHORT G_M000_IG216
       jmp      SHORT G_M000_IG220

G_M000_IG219:                ;; offset=0x1C94
       mov      ecx, dword ptr [rbp-0xCC]
       mov      eax, ecx
       mov      r11d, eax
       jmp      G_M000_IG42

G_M000_IG220:                ;; offset=0x1CA4
       xor      ecx, ecx
       xor      r11d, r11d
       jmp      G_M000_IG42

G_M000_IG221:                ;; offset=0x1CAE
       mov      edx, dword ptr [rbp-0x144]
       mov      dword ptr [rbp-0x170], edx
       mov      r8d, dword ptr [rbp-0x148]
       mov      dword ptr [rbp-0x16C], r8d
       mov      r10d, dword ptr [rbp-0x14C]
       mov      dword ptr [rbp-0x168], r10d
       lea      rdx, [rbp-0x170]
       mov      r11, 0x7FF9E87E02C0
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      edx, eax
       mov      rax, gword ptr [rbp-0x1A0]
       jmp      G_M000_IG34

G_M000_IG222:                ;; offset=0x1CF8
       mov      rcx, qword ptr [r10+0x10]
       mov      qword ptr [rbp-0xE0], rcx
       mov      ecx, dword ptr [r10+0x18]
       mov      dword ptr [rbp-0xD8], ecx
       mov      ecx, dword ptr [rbp-0x144]
       mov      dword ptr [rbp-0x170], ecx
       mov      r10d, dword ptr [rbp-0x148]
       mov      dword ptr [rbp-0x16C], r10d
       mov      r10d, dword ptr [rbp-0x14C]
       mov      dword ptr [rbp-0x168], r10d
       lea      rdx, [rbp-0x170]
       lea      rcx, [rbp-0xE0]
       call     [SpatialLab.Smoke.Site:Equals(SpatialLab.Smoke.Site):bool:this]
       test     eax, eax
       mov      rax, gword ptr [rbp-0x1A0]
       mov      r10, bword ptr [rbp-0x228]
       je       G_M000_IG44
       jmp      G_M000_IG247

G_M000_IG223:                ;; offset=0x1D64
       mov      ecx, r10d
       shl      rcx, 5
       cmp      dword ptr [r11+rcx+0x18], edx
       jne      G_M000_IG224
       mov      dword ptr [rbp-0xBC], r10d
       mov      ecx, r10d
       shl      rcx, 5
       mov      gword ptr [rbp-0x1D0], r11
       mov      rdx, qword ptr [r11+rcx+0x20]
       mov      qword ptr [rbp-0x170], rdx
       mov      edx, dword ptr [r11+rcx+0x28]
       mov      dword ptr [rbp-0x168], edx
       mov      ecx, dword ptr [rbp-0x144]
       mov      dword ptr [rbp-0x180], ecx
       mov      edx, dword ptr [rbp-0x148]
       mov      dword ptr [rbp-0x17C], edx
       mov      ecx, dword ptr [rbp-0x14C]
       mov      dword ptr [rbp-0x178], ecx
       lea      r8, [rbp-0x180]
       lea      rdx, [rbp-0x170]
       mov      rcx, gword ptr [rbp-0x1D8]
       mov      r11, 0x7FF9E87E02B8
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       mov      rax, gword ptr [rbp-0x1A0]
       mov      r10d, dword ptr [rbp-0xBC]
       mov      r11, gword ptr [rbp-0x1D0]
       jne      G_M000_IG247

G_M000_IG224:                ;; offset=0x1E05
       mov      r10d, r10d
       shl      r10, 5
       mov      r10d, dword ptr [r11+r10+0x1C]
       mov      ecx, r10d
       mov      r10d, dword ptr [rbp-0xB8]
       inc      r10d
       cmp      dword ptr [r11+0x08], r10d
       mov      gword ptr [rbp-0x1D0], r11
       mov      dword ptr [rbp-0xB8], r10d
       mov      edx, dword ptr [rbp-0xB4]
       jb       G_M000_IG245
       mov      r10d, ecx

G_M000_IG225:                ;; offset=0x1E3F
       mov      r11, gword ptr [rbp-0x1D0]
       cmp      dword ptr [r11+0x08], r10d
       ja       G_M000_IG223
       jmp      G_M000_IG35

G_M000_IG226:                ;; offset=0x1E55
       mov      r10d, dword ptr [r9+0x3C]
       mov      ecx, dword ptr [r9+0x3C]
       cmp      ecx, dword ptr [r11+0x08]
       jae      G_M000_IG253
       shl      rcx, 5
       mov      ecx, dword ptr [r11+rcx+0x1C]
       neg      ecx
       add      ecx, -3
       mov      dword ptr [r9+0x3C], ecx
       dec      dword ptr [r9+0x40]
       mov      rcx, r11
       jmp      G_M000_IG37

G_M000_IG227:                ;; offset=0x1E85
       cmp      ecx, 0x7FFFFFC3
       jge      SHORT G_M000_IG228
       mov      r11d, 0x7FFFFFC3
       mov      eax, r11d
       jmp      G_M000_IG47

G_M000_IG228:                ;; offset=0x1E9B
       jmp      G_M000_IG46

G_M000_IG229:                ;; offset=0x1EA0
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG51

G_M000_IG230:                ;; offset=0x1EAA
       jmp      SHORT G_M000_IG236

G_M000_IG231:                ;; offset=0x1EAC
       jmp      SHORT G_M000_IG236

G_M000_IG232:                ;; offset=0x1EAE
       jmp      SHORT G_M000_IG236

G_M000_IG233:                ;; offset=0x1EB0
       jmp      SHORT G_M000_IG236

G_M000_IG234:                ;; offset=0x1EB2
       mov      rcx, r11
       call     [System.Buffer:BulkMoveWithWriteBarrierBatch(byref,byref,nuint)]
       jmp      G_M000_IG51

G_M000_IG235:                ;; offset=0x1EC0
       xor      ecx, ecx
       mov      dword ptr [rbp-0xEC], ecx
       jmp      SHORT G_M000_IG237

G_M000_IG236:                ;; offset=0x1ECA
       mov      rcx, rdx
       xor      edx, edx
       call     [System.Array:GetLowerBound(int):int:this]
       mov      dword ptr [rbp-0xEC], eax

G_M000_IG237:                ;; offset=0x1EDB
       mov      rcx, gword ptr [rbp-0x1F8]
       xor      edx, edx
       call     [System.Array:GetLowerBound(int):int:this]
       mov      r9d, eax
       mov      eax, dword ptr [rbp-0xE8]
       mov      dword ptr [rsp+0x20], eax
       xor      ecx, ecx
       mov      dword ptr [rsp+0x28], ecx
       mov      rcx, gword ptr [rbp-0x200]
       mov      edx, dword ptr [rbp-0xEC]
       mov      r8, gword ptr [rbp-0x1F8]
       call     [System.Array:CopyImpl(System.Array,int,System.Array,int,int,bool)]
       jmp      G_M000_IG51

G_M000_IG238:                ;; offset=0x1F1C
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG253
       mov      r10d, ecx
       shl      r10, 5
       lea      r10, bword ptr [rax+r10+0x10]
       mov      bword ptr [rbp-0x230], r10
       cmp      dword ptr [r10+0x0C], -1
       jl       SHORT G_M000_IG239
       mov      r9d, dword ptr [r10+0x08]
       mov      r11, gword ptr [r8+0x08]
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      r10d, dword ptr [r11+0x08]
       imul     r10, r9
       shr      r10, 32
       cmp      r10d, dword ptr [r11+0x08]
       jae      G_M000_IG253
       mov      r10d, r10d
       lea      r10, bword ptr [r11+4*r10+0x10]
       mov      r9d, dword ptr [r10]
       dec      r9d
       mov      r11, bword ptr [rbp-0x230]
       mov      dword ptr [r11+0x0C], r9d
       lea      r9d, [rcx+0x01]
       mov      dword ptr [r10], r9d

G_M000_IG239:                ;; offset=0x1F89
       inc      ecx
       mov      edx, dword ptr [rbp-0xE8]
       cmp      ecx, edx
       jl       SHORT G_M000_IG238
       jmp      G_M000_IG55

G_M000_IG240:                ;; offset=0x1F9A
       add      rcx, 92
       mov      edx, r12d
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG254
       mov      ecx, edx
       jmp      G_M000_IG10

G_M000_IG241:                ;; offset=0x1FB1
       add      rcx, 92
       mov      edx, r12d
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG254
       jmp      G_M000_IG64

G_M000_IG242:                ;; offset=0x1FC6
       add      rcx, 92
       mov      edx, r13d
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG254
       mov      ecx, edx
       jmp      G_M000_IG75

G_M000_IG243:                ;; offset=0x1FDD
       add      rcx, 92
       mov      eax, r13d
       sub      eax, dword ptr [rcx+0x04]
       jo       G_M000_IG254
       mov      ecx, eax
       jmp      G_M000_IG86

G_M000_IG244:                ;; offset=0x1FF4
       mov      ebx, esi
       mov      rcx, 0x7FF9E88A7C98
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      dword ptr [rsi+0x08], ebx
       mov      rcx, 0x7FF9E899DF28
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       call     [System.SR:get_ArgumentOutOfRange_IndexMustBeLess():System.String]
       mov      r9, rax
       mov      r8, rsi
       mov      rcx, rbx
       mov      rdx, 0x1B99C70B490
       call     [System.ArgumentOutOfRangeException:.ctor(System.String,System.Object,System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG245:                ;; offset=0x2045
       call     [System.ThrowHelper:ThrowInvalidOperationException_ConcurrentOperationsNotSupported()]
       int3

G_M000_IG246:                ;; offset=0x204C
       mov      rcx, 0x7FF9E8A096A8
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       mov      rcx, rbx
       mov      rdx, 0x1B99C70B320
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG247:                ;; offset=0x207A
       mov      esi, dword ptr [rbp-0x144]
       mov      dword ptr [rbp-0x170], esi
       mov      ebx, dword ptr [rbp-0x148]
       mov      dword ptr [rbp-0x16C], ebx
       mov      ebx, dword ptr [rbp-0x14C]
       mov      dword ptr [rbp-0x168], ebx
       lea      rcx, [rbp-0x170]
       call     [System.ThrowHelper:ThrowAddingDuplicateWithKeyArgumentException[SpatialLab.Smoke.Site](SpatialLab.Smoke.Site)]
       int3

G_M000_IG248:                ;; offset=0x20AC
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG94

G_M000_IG249:                ;; offset=0x20B6
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x300]
       jmp      G_M000_IG185

G_M000_IG250:                ;; offset=0x20C7
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG187

G_M000_IG251:                ;; offset=0x20D1
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG191

G_M000_IG252:                ;; offset=0x20DF
       call     CORINFO_HELP_POLL_GC
       mov      rbx, gword ptr [rbp+0x300]
       jmp      G_M000_IG200

G_M000_IG253:                ;; offset=0x20F0
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG254:                ;; offset=0x20F6
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG255:                ;; offset=0x20FC
       sub      rsp, 56
       vzeroupper

G_M000_IG256:                ;; offset=0x2103
       cmp      gword ptr [rbp+0x220], 0
       je       SHORT G_M000_IG258

G_M000_IG257:                ;; offset=0x210D
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E02A0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG258:                ;; offset=0x2121
       nop

G_M000_IG259:                ;; offset=0x2122
       add      rsp, 56
       ret

RWD00  	dq	3FCC28F5C28F5C29h	;         0.22
RWD08  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD24  	dq	3FAEB851EB851EB8h	;         0.06
RWD32  	dq	3FE0000000000000h	;          0.5
RWD40  	dq	0000000000000001h
RWD48  	dq	3FC3333333333333h	;         0.15
RWD56  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD72  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD88  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD104 	dq	4030000000000000h	;           16
RWD112 	dq	3FF0000000000000h	;            1
RWD120 	dq	3FD0000000000000h	;         0.25
RWD128 	dq	3FA1EB851EB851ECh	;        0.035
RWD136 	dq	3FF8000000000000h	;          1.5
RWD144 	dq	3FB70A3D70A3D70Ah	;         0.09
RWD152 	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD168 	dq	3F947AE147AE147Bh	;         0.02
RWD176 	dq	3FC70A3D70A3D70Ah

; Total bytes of code 8487

; Assembly listing for method SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; partially interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 464
       lea      rbp, [rsp+0x1D0]
       xor      eax, eax
       mov      qword ptr [rbp-0x148], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 zmmword ptr [rbp-0x140], zmm4
       vmovdqu32 zmmword ptr [rbp-0x100], zmm4
       vmovdqu32 zmmword ptr [rbp-0xC0], zmm4
       vmovdqu32 zmmword ptr [rbp-0x80], zmm4
       vmovdqu32 zmmword ptr [rbp-0x40], zmm4
       mov      gword ptr [rbp+0x10], rcx
       mov      bword ptr [rbp+0x18], rdx
       mov      bword ptr [rbp+0x20], r8

G_M000_IG02:                ;; offset=0x004C
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_A():SpatialLab.Smoke.SmokeField+Node:this]
       mov      gword ptr [rbp-0x08], rax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_B():SpatialLab.Smoke.SmokeField+Node:this]
       mov      gword ptr [rbp-0x10], rax
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG05
       jne      SHORT G_M000_IG05
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   xmm0, qword ptr [rax+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG04
       jne      SHORT G_M000_IG04
       mov      rcx, 0x7FF9E8D2C868
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG03:                ;; offset=0x00A2
       add      rsp, 464
       pop      rbp
       ret

G_M000_IG04:                ;; offset=0x00AB
       mov      rcx, 0x7FF9E8D2C86C
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG05:                ;; offset=0x00BA
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       mov      rax, gword ptr [rbp-0x10]
       vsubsd   xmm0, xmm0, qword ptr [rax+0x30]
       vmovsd   qword ptr [rbp-0x48], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Distance():double:this]
       vmovsd   xmm1, qword ptr [rbp-0x48]
       vdivsd   xmm0, xmm1, xmm0
       vmovsd   qword ptr [rbp-0x18], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmovsd   qword ptr [rbp-0x50], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x50]
       vmovsd   qword ptr [rbp-0x58], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       test     eax, eax
       jne      G_M000_IG09
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Spread():double:this]
       vmovsd   qword ptr [rbp-0x120], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x58]
       vmovsd   qword ptr [rbp-0x128], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x120]
       vmovsd   qword ptr [rbp-0x130], xmm0
       mov      rax, gword ptr [rbp-0x08]
       movzx    rax, byte  ptr [rax+0x56]
       test     eax, eax
       jne      G_M000_IG07
       mov      rax, gword ptr [rbp-0x10]
       movzx    rax, byte  ptr [rax+0x56]
       test     eax, eax
       jne      SHORT G_M000_IG06
       mov      rcx, 0x7FF9E8D2C870
       call     CORINFO_HELP_COUNTPROFILE32
       vmovsd   xmm0, qword ptr [rbp-0x128]
       vmovsd   qword ptr [rbp-0x138], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x130]
       vmovsd   qword ptr [rbp-0x140], xmm0
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       mov      rax, gword ptr [rbp-0x10]
       vaddsd   xmm0, xmm0, qword ptr [rax+0x30]
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD00]
       vmovddup xmm1, qword ptr [reloc @RWD08]
       vminsd   xmm0, xmm1, xmm0
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, qword ptr [reloc @RWD24]
       vmovsd   qword ptr [rbp-0x148], xmm0
       jmp      SHORT G_M000_IG08

G_M000_IG06:                ;; offset=0x01C5
       mov      rcx, 0x7FF9E8D2C874
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG07:                ;; offset=0x01D4
       vmovsd   xmm0, qword ptr [rbp-0x128]
       vmovsd   qword ptr [rbp-0x138], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x130]
       vmovsd   qword ptr [rbp-0x140], xmm0
       mov      rax, 0x3FCC28F5C28F5C29
       mov      qword ptr [rbp-0x148], rax

G_M000_IG08:                ;; offset=0x0201
       vmovsd   xmm0, qword ptr [rbp-0x138]
       vmovsd   qword ptr [rbp-0x78], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x140]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x148]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x18]
       vmovsd   qword ptr [rbp-0x80], xmm0
       jmp      G_M000_IG13

G_M000_IG09:                ;; offset=0x022A
       vmovsd   xmm0, qword ptr [rbp-0x58]
       vmovsd   qword ptr [rbp-0x60], xmm0
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG10
       je       G_M000_IG11

G_M000_IG10:                ;; offset=0x024D
       mov      rax, gword ptr [rbp-0x08]
       mov      rcx, qword ptr [rax+0x5C]
       mov      qword ptr [rbp-0x110], rcx
       mov      ecx, dword ptr [rax+0x64]
       mov      dword ptr [rbp-0x108], ecx
       mov      rax, gword ptr [rbp-0x08]
       mov      eax, dword ptr [rax+0x50]
       mov      dword ptr [rbp-0x114], eax
       vmovsd   xmm0, qword ptr [rbp-0x60]
       vmovsd   qword ptr [rbp-0x68], xmm0
       mov      rax, qword ptr [rbp-0x110]
       mov      qword ptr [rbp-0x158], rax
       mov      eax, dword ptr [rbp-0x108]
       mov      dword ptr [rbp-0x150], eax
       mov      rcx, gword ptr [rbp-0x08]
       cmp      dword ptr [rcx], ecx
       call     [SpatialLab.Smoke.SmokeField+Node:get_Height():int:this]
       mov      dword ptr [rbp-0x15C], eax
       mov      r9d, dword ptr [rbp-0x15C]
       lea      rdx, [rbp-0x158]
       mov      r8d, dword ptr [rbp-0x114]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]
       vmovsd   qword ptr [rbp-0x70], xmm0
       jmp      SHORT G_M000_IG12

G_M000_IG11:                ;; offset=0x02CE
       mov      rcx, 0x7FF9E8D2C878
       call     CORINFO_HELP_COUNTPROFILE32
       vmovsd   xmm0, qword ptr [rbp-0x60]
       vmovsd   qword ptr [rbp-0x68], xmm0
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Rise():double:this]
       vmovsd   qword ptr [rbp-0x70], xmm0

G_M000_IG12:                ;; offset=0x02F6
       mov      rcx, 0x7FF9E8D2C87C
       call     CORINFO_HELP_COUNTPROFILE32
       vmovsd   xmm0, qword ptr [rbp-0x68]
       vmovsd   qword ptr [rbp-0x78], xmm0
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x70]
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   xmm1, qword ptr [rax+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD32]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmovsd   xmm1, qword ptr [rbp-0x18]
       vmulsd   xmm1, xmm1, qword ptr [reloc @RWD40]
       vaddsd   xmm0, xmm0, xmm1
       vmovsd   qword ptr [rbp-0x80], xmm0

G_M000_IG13:                ;; offset=0x0350
       vmovsd   xmm0, qword ptr [rbp-0x78]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x80]
       vmovsd   qword ptr [rbp-0x20], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       test     eax, eax
       je       G_M000_IG16
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_ShearMixing():bool:this]
       test     eax, eax
       je       G_M000_IG25
       vmovsd   xmm0, qword ptr [rbp-0x18]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG14
       je       G_M000_IG24

G_M000_IG14:                ;; offset=0x0398
       mov      rcx, 0x7FF9E8D2C880
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmovsd   qword ptr [rbp-0xD0], xmm0
       mov      rax, gword ptr [rbp-0x08]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x08]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_X():int:this]
       mov      dword ptr [rbp-0xD4], eax
       mov      rax, gword ptr [rbp-0x10]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x10]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_X():int:this]
       mov      dword ptr [rbp-0x160], eax
       mov      edx, dword ptr [rbp-0x160]
       mov      ecx, dword ptr [rbp-0xD4]
       call     [System.Math:Max(int,int):int]
       mov      dword ptr [rbp-0xD8], eax
       mov      rax, gword ptr [rbp-0x10]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x10]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_Y():int:this]
       mov      dword ptr [rbp-0xDC], eax
       mov      rax, gword ptr [rbp-0x08]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x08]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_Z():int:this]
       mov      dword ptr [rbp-0xE0], eax
       xor      eax, eax
       mov      qword ptr [rbp-0xF0], rax
       mov      dword ptr [rbp-0xE8], eax
       mov      rax, gword ptr [rbp-0x10]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x10]
       lea      rcx, bword ptr [rax+0x5C]
       call     [SpatialLab.Smoke.Site:get_Z():int:this]
       mov      dword ptr [rbp-0x164], eax
       mov      edx, dword ptr [rbp-0x164]
       mov      ecx, dword ptr [rbp-0xE0]
       call     [System.Math:Max(int,int):int]
       mov      dword ptr [rbp-0x168], eax
       mov      r9d, dword ptr [rbp-0x168]
       lea      rcx, [rbp-0xF0]
       mov      edx, dword ptr [rbp-0xD8]
       mov      r8d, dword ptr [rbp-0xDC]
       call     [SpatialLab.Smoke.Site:.ctor(int,int,int):this]
       mov      rax, qword ptr [rbp-0xF0]
       mov      qword ptr [rbp-0x100], rax
       mov      eax, dword ptr [rbp-0xE8]
       mov      dword ptr [rbp-0xF8], eax
       mov      rax, qword ptr [rbp-0x100]
       mov      qword ptr [rbp-0x178], rax
       mov      eax, dword ptr [rbp-0xF8]
       mov      dword ptr [rbp-0x170], eax

G_M000_IG15:                ;; offset=0x04CE
       mov      rax, gword ptr [rbp-0x10]
       mov      edx, dword ptr [rax+0x50]
       mov      rax, gword ptr [rbp-0x08]
       mov      ecx, dword ptr [rax+0x50]
       call     [System.Math:Min(int,int):int]
       mov      dword ptr [rbp-0x17C], eax
       mov      r8d, dword ptr [rbp-0x17C]
       lea      rdx, [rbp-0x178]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0xD0]
       vmulsd   xmm0, xmm0, qword ptr [rbp-0x18]
       vaddsd   xmm0, xmm0, qword ptr [rbp-0x20]
       vmovsd   qword ptr [rbp-0x20], xmm0

G_M000_IG16:                ;; offset=0x0516
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Drift():SpatialLab.Smoke.SmokeDrift:this]
       test     rax, rax
       jne      SHORT G_M000_IG18
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_ProbeY():System.Nullable`1[int]:this]
       mov      qword ptr [rbp-0x30], rax
       lea      rcx, [rbp-0x30]
       call     [System.Nullable`1[int]:get_HasValue():bool:this]
       test     eax, eax
       je       G_M000_IG23

G_M000_IG17:                ;; offset=0x0545
       mov      rcx, 0x7FF9E8D2C884
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG18:                ;; offset=0x0554
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       mov      dword ptr [rbp-0x84], eax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmovsd   qword ptr [rbp-0x188], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vmovsd   qword ptr [rsp+0x28], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x188]
       vmovsd   qword ptr [rsp+0x20], xmm0
       mov      rdx, gword ptr [rbp-0x08]
       mov      r8, gword ptr [rbp-0x10]
       mov      r9d, dword ptr [rbp-0x84]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovsd   qword ptr [rbp-0x20], xmm0

G_M000_IG19:                ;; offset=0x05AB
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x27C], 2
       jne      G_M000_IG20
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x30]
       mov      rax, gword ptr [rbp-0x10]
       vsubsd   xmm0, xmm0, qword ptr [rax+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD48]
       vucomisd xmm0, qword ptr [reloc @RWD64]
       jbe      G_M000_IG22
       mov      rcx, 0x7FF9E8D2C888
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0x08]
       movzx    rax, byte  ptr [rax+0x58]
       mov      dword ptr [rbp-0xC4], eax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       mov      dword ptr [rbp-0x18C], eax
       mov      r8d, dword ptr [rbp-0x18C]
       mov      rdx, gword ptr [rbp-0x10]
       mov      rcx, gword ptr [rbp-0x08]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, dword ptr [rbp-0xC4]
       mov      rcx, gword ptr [rbp-0x08]
       mov      byte  ptr [rcx+0x58], al
       mov      rax, gword ptr [rbp-0x10]
       movzx    rax, byte  ptr [rax+0x58]
       mov      dword ptr [rbp-0xC8], eax
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Up():bool:this]
       mov      dword ptr [rbp-0x190], eax
       mov      r8d, dword ptr [rbp-0x190]
       mov      rdx, gword ptr [rbp-0x08]
       mov      rcx, gword ptr [rbp-0x10]
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, dword ptr [rbp-0xC8]
       mov      rcx, gword ptr [rbp-0x10]
       mov      byte  ptr [rcx+0x58], al

G_M000_IG20:                ;; offset=0x0673
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG26
       jne      SHORT G_M000_IG26
       mov      rcx, 0x7FF9E8D2C88C
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG21:                ;; offset=0x0694
       add      rsp, 464
       pop      rbp
       ret

G_M000_IG22:                ;; offset=0x069D
       mov      rcx, 0x7FF9E8D2C890
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      SHORT G_M000_IG20

G_M000_IG23:                ;; offset=0x06AE
       mov      rcx, 0x7FF9E8D2C894
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG19

G_M000_IG24:                ;; offset=0x06C2
       mov      rcx, 0x7FF9E8D2C898
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG16

G_M000_IG25:                ;; offset=0x06D6
       mov      rcx, 0x7FF9E8D2C89C
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG16

G_M000_IG26:                ;; offset=0x06EA
       mov      rax, bword ptr [rbp+0x20]
       mov      rax, qword ptr [rax]
       mov      qword ptr [rbp-0x38], rax
       mov      rax, qword ptr [rbp-0x38]
       add      rax, 1
       jo       G_M000_IG30
       mov      rcx, bword ptr [rbp+0x20]
       mov      qword ptr [rcx], rax
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   xmm0, qword ptr [rax+0x38]
       vsubsd   xmm0, xmm0, qword ptr [rbp-0x20]
       mov      rax, gword ptr [rbp-0x08]
       vmovsd   qword ptr [rax+0x38], xmm0
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   xmm0, qword ptr [rax+0x38]
       vaddsd   xmm0, xmm0, qword ptr [rbp-0x20]
       mov      rax, gword ptr [rbp-0x10]
       vmovsd   qword ptr [rax+0x38], xmm0
       mov      dword ptr [rbp-0x3C], 1
       mov      rax, gword ptr [rbp-0x10]
       mov      byte  ptr [rax+0x57], 1
       mov      rax, gword ptr [rbp-0x08]
       mov      ecx, dword ptr [rbp-0x3C]
       mov      byte  ptr [rax+0x57], cl
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       ja       SHORT G_M000_IG27
       mov      rax, gword ptr [rbp-0x08]
       mov      gword ptr [rbp-0x90], rax
       jmp      SHORT G_M000_IG28

G_M000_IG27:                ;; offset=0x076D
       mov      rcx, 0x7FF9E8D2C8A0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0x10]
       mov      gword ptr [rbp-0x90], rax

G_M000_IG28:                ;; offset=0x0787
       mov      rcx, 0x7FF9E8D2C8A4
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0x90]
       mov      gword ptr [rbp-0x28], rax
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   xmm0, qword ptr [rbp-0x20]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD48]
       vaddsd   xmm0, xmm0, qword ptr [rax+0x40]
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   qword ptr [rax+0x40], xmm0
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   xmm0, qword ptr [rax+0x48]
       vmovsd   qword ptr [rbp-0x98], xmm0
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   xmm0, qword ptr [rax+0x10]
       vmovsd   qword ptr [rbp-0xA0], xmm0
       vmovsd   xmm0, qword ptr [rbp-0x98]
       vmovaps  xmmword ptr [rbp-0xB0], xmm0
       vmovaps  xmm0, xmmword ptr [rbp-0xB0]
       vmovups  xmmword ptr [rbp-0x1A0], xmm0
       mov      rcx, bword ptr [rbp+0x18]
       call     [SpatialLab.Smoke.SmokeField+Face:get_Area():double:this]
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD72]
       vmovsd   xmm1, qword ptr [rbp-0xA0]
       vdivsd   xmm0, xmm1, xmm0
       vmovddup xmm1, qword ptr [reloc @RWD08]
       vminsd   xmm0, xmm1, xmm0
       vmovsd   xmm1, qword ptr [rbp-0x20]
       vandps   xmm1, xmm1, xmmword ptr [reloc @RWD48]
       vmulsd   xmm0, xmm0, xmm1
       vmovaps  xmmword ptr [rbp-0xC0], xmm0
       vmovups  xmm0, xmmword ptr [rbp-0x1A0]
       vrangesd xmm0, xmm0, qword ptr [rbp-0xC0], 5
       vmovaps  xmm1, xmmword ptr [rbp-0xB0]
       vmovaps  xmm2, xmmword ptr [rbp-0xC0]
       vfixupimmsd xmm1, xmm2, qword ptr [reloc @RWD80], 0
       vfixupimmsd xmm0, xmm1, qword ptr [reloc @RWD80], 0
       mov      rax, gword ptr [rbp-0x28]
       vmovsd   qword ptr [rax+0x48], xmm0

G_M000_IG29:                ;; offset=0x0879
       add      rsp, 464
       pop      rbp
       ret

G_M000_IG30:                ;; offset=0x0882
       call     CORINFO_HELP_OVERFLOW
       int3

RWD00  	dq	3FD0000000000000h	;         0.25
RWD08  	dq	3FF0000000000000h	;            1
RWD16  	dq	3FC3333333333333h	;         0.15
RWD24  	dq	3FA1EB851EB851ECh	;        0.035
RWD32  	dq	3FF8000000000000h	;          1.5
RWD40  	dq	3FB70A3D70A3D70Ah	;         0.09
RWD48  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD64  	dq	3FAEB851EB851EB8h	;         0.06
RWD72  	dq	4030000000000000h	;           16
RWD80  	dq	0000000000000001h

; Total bytes of code 2184

; Assembly listing for method SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rsp based frame
; partially interruptible
; with Synthesized PGO: fgCalledCount is 71744
; 4 inlinees with PGO data; 23 single block inlinees; 0 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     r14
       push     rdi
       push     rsi
       push     rbp
       push     rbx
       sub      rsp, 128
       vmovaps  xmmword ptr [rsp+0x70], xmm6
       vmovaps  xmmword ptr [rsp+0x60], xmm7
       vmovaps  xmmword ptr [rsp+0x50], xmm8
       mov      rbx, rcx
       mov      rsi, r8

G_M000_IG02:                ;; offset=0x0025
       mov      rdi, gword ptr [rdx]
       mov      rbp, gword ptr [rdx+0x08]
       vmovsd   xmm6, qword ptr [rdx+0x10]
       movzx    r14, byte  ptr [rdx+0x20]
       vmovsd   xmm0, qword ptr [rdi+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG03
       je       G_M000_IG15

G_M000_IG03:                ;; offset=0x004B
       vmovsd   xmm0, qword ptr [rdi+0x30]
       vmovsd   xmm1, qword ptr [rbp+0x30]
       vsubsd   xmm2, xmm0, xmm1
       vdivsd   xmm7, xmm2, qword ptr [rdx+0x18]
       test     r14d, r14d
       jne      G_M000_IG16

G_M000_IG04:                ;; offset=0x0067
       vmovsd   xmm2, qword ptr [rbx+0x1E0]
       cmp      byte  ptr [rdi+0x56], 0
       jne      G_M000_IG21

G_M000_IG05:                ;; offset=0x0078
       cmp      byte  ptr [rbp+0x56], 0
       jne      G_M000_IG21
       vaddsd   xmm0, xmm0, xmm1
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD00]
       vmovddup xmm1, qword ptr [reloc @RWD08]
       vminsd   xmm0, xmm1, xmm0
       vmulsd   xmm0, xmm0, qword ptr [reloc @RWD16]
       vaddsd   xmm0, xmm0, qword ptr [reloc @RWD24]

G_M000_IG06:                ;; offset=0x00AA
       vmulsd   xmm0, xmm2, xmm0
       vmulsd   xmm8, xmm0, xmm7

G_M000_IG07:                ;; offset=0x00B2
       vmulsd   xmm8, xmm8, xmm6
       test     r14d, r14d
       jne      G_M000_IG19

G_M000_IG08:                ;; offset=0x00BF
       cmp      gword ptr [rbx+0x80], 0
       jne      G_M000_IG25

G_M000_IG09:                ;; offset=0x00CD
       movzx    rcx, byte  ptr [rbx+0x2F0]
       test     ecx, ecx
       jne      G_M000_IG25

G_M000_IG10:                ;; offset=0x00DC
       cmp      dword ptr [rbx+0x27C], 2
       jne      SHORT G_M000_IG12

G_M000_IG11:                ;; offset=0x00E5
       vmovsd   xmm0, qword ptr [rdi+0x30]
       vsubsd   xmm0, xmm0, qword ptr [rbp+0x30]
       vandps   xmm0, xmm0, xmmword ptr [reloc @RWD32]
       vucomisd xmm0, qword ptr [reloc @RWD48]
       ja       G_M000_IG20

G_M000_IG12:                ;; offset=0x0105
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm8, xmm0
       jp       SHORT G_M000_IG13
       je       G_M000_IG14

G_M000_IG13:                ;; offset=0x0115
       mov      rax, qword ptr [rsi]
       add      rax, 1
       jo       G_M000_IG26
       mov      qword ptr [rsi], rax
       vmovsd   xmm0, qword ptr [rdi+0x38]
       vsubsd   xmm0, xmm0, xmm8
       vmovsd   qword ptr [rdi+0x38], xmm0
       vaddsd   xmm0, xmm8, qword ptr [rbp+0x38]
       vmovsd   qword ptr [rbp+0x38], xmm0
       mov      byte  ptr [rbp+0x57], 1
       mov      byte  ptr [rdi+0x57], 1
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm8, xmm0
       cmovbe   rbp, rdi
       vandps   xmm8, xmm8, xmmword ptr [reloc @RWD32]
       vaddsd   xmm0, xmm8, qword ptr [rbp+0x40]
       vmovsd   qword ptr [rbp+0x40], xmm0
       vmovsd   xmm0, qword ptr [rbp+0x48]
       vmovsd   xmm1, qword ptr [rbp+0x10]
       vmulsd   xmm2, xmm6, qword ptr [reloc @RWD56]
       vdivsd   xmm1, xmm1, xmm2
       vmovddup xmm2, qword ptr [reloc @RWD08]
       vminsd   xmm1, xmm2, xmm1
       vmulsd   xmm1, xmm8, xmm1
       vrangesd xmm2, xmm0, xmm1, 5
       vmovddup xmm3, qword ptr [reloc @RWD64]
       vfixupimmsd xmm0, xmm1, xmm3, 0
       vfixupimmsd xmm2, xmm0, xmm3, 0
       vmovsd   qword ptr [rbp+0x48], xmm2

G_M000_IG14:                ;; offset=0x01AC
       vmovaps  xmm6, xmmword ptr [rsp+0x70]
       vmovaps  xmm7, xmmword ptr [rsp+0x60]
       vmovaps  xmm8, xmmword ptr [rsp+0x50]
       add      rsp, 128
       pop      rbx
       pop      rbp
       pop      rsi
       pop      rdi
       pop      r14
       ret

G_M000_IG15:                ;; offset=0x01CC
       vmovsd   xmm0, qword ptr [rbp+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG03
       jne      G_M000_IG03
       jmp      SHORT G_M000_IG14

G_M000_IG16:                ;; offset=0x01E7
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG17
       je       G_M000_IG22

G_M000_IG17:                ;; offset=0x01F7
       mov      edx, dword ptr [rdi+0x5C]
       mov      ecx, dword ptr [rdi+0x60]
       mov      r8d, dword ptr [rdi+0x64]
       mov      r9d, dword ptr [rdi+0x50]
       mov      eax, r9d
       mov      r10d, 1
       cmp      byte  ptr [rdi+0x54], 0
       cmovne   r9d, r10d
       mov      dword ptr [rsp+0x30], edx
       mov      dword ptr [rsp+0x34], ecx
       mov      dword ptr [rsp+0x38], r8d
       lea      rdx, [rsp+0x30]
       mov      rcx, rbx
       mov      r8d, eax
       call     [SpatialLab.Smoke.SmokeField:LocalRise(SpatialLab.Smoke.Site,int,int):double:this]

G_M000_IG18:                ;; offset=0x0234
       vmulsd   xmm0, xmm0, qword ptr [rdi+0x30]
       vmovsd   xmm1, qword ptr [rbp+0x30]
       vdivsd   xmm1, xmm1, qword ptr [reloc @RWD72]
       vaddsd   xmm1, xmm1, qword ptr [reloc @RWD08]
       vdivsd   xmm0, xmm0, xmm1
       vmulsd   xmm1, xmm7, qword ptr [reloc @RWD80]
       vaddsd   xmm8, xmm0, xmm1
       jmp      G_M000_IG07

G_M000_IG19:                ;; offset=0x0263
       cmp      byte  ptr [rbx+0x295], 0
       je       G_M000_IG08
       jmp      SHORT G_M000_IG23

G_M000_IG20:                ;; offset=0x0272
       movzx    rbx, byte  ptr [rdi+0x58]
       mov      rcx, rdi
       mov      rdx, rbp
       mov      r8d, r14d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, ebx
       mov      byte  ptr [rdi+0x58], al
       movzx    rbx, byte  ptr [rbp+0x58]
       mov      rcx, rbp
       mov      rdx, rdi
       mov      r8d, r14d
       call     [SpatialLab.Smoke.SmokeField:NeedsDetail(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool):bool]
       or       eax, ebx
       mov      byte  ptr [rbp+0x58], al
       jmp      G_M000_IG12

G_M000_IG21:                ;; offset=0x02A7
       vmovsd   xmm0, qword ptr [reloc @RWD88]
       jmp      G_M000_IG06

G_M000_IG22:                ;; offset=0x02B4
       vmovsd   xmm0, qword ptr [rbx+0x1D8]
       jmp      G_M000_IG18

G_M000_IG23:                ;; offset=0x02C0
       vxorps   xmm0, xmm0, xmm0
       vucomisd xmm7, xmm0
       jp       SHORT G_M000_IG24
       je       G_M000_IG08

G_M000_IG24:                ;; offset=0x02D0
       mov      edx, dword ptr [rdi+0x5C]
       mov      ecx, dword ptr [rbp+0x5C]
       cmp      edx, ecx
       cmovl    edx, ecx
       mov      r8d, dword ptr [rbp+0x60]
       mov      r9d, dword ptr [rdi+0x64]
       mov      ecx, dword ptr [rbp+0x64]
       cmp      r9d, ecx
       cmovl    r9d, ecx
       xor      ecx, ecx
       mov      qword ptr [rsp+0x40], rcx
       mov      dword ptr [rsp+0x48], ecx
       lea      rcx, [rsp+0x40]
       call     [SpatialLab.Smoke.Site:.ctor(int,int,int):this]
       mov      edx, dword ptr [rsp+0x40]
       mov      ecx, dword ptr [rsp+0x44]
       mov      r8d, dword ptr [rsp+0x48]
       mov      eax, dword ptr [rdi+0x50]
       mov      r10d, dword ptr [rbp+0x50]
       cmp      eax, r10d
       cmovg    eax, r10d
       mov      dword ptr [rsp+0x30], edx
       mov      dword ptr [rsp+0x34], ecx
       mov      dword ptr [rsp+0x38], r8d
       lea      rdx, [rsp+0x30]
       mov      rcx, rbx
       mov      r8d, eax
       call     [SpatialLab.Smoke.SmokeField:Mixing(SpatialLab.Smoke.Site,int):double:this]
       vmulsd   xmm0, xmm0, xmm6
       vmulsd   xmm0, xmm0, xmm7
       vaddsd   xmm8, xmm8, xmm0
       jmp      G_M000_IG08

G_M000_IG25:                ;; offset=0x034D
       vmovsd   qword ptr [rsp+0x20], xmm6
       vmovsd   qword ptr [rsp+0x28], xmm8
       mov      rcx, rbx
       mov      rdx, rdi
       mov      r8, rbp
       mov      r9d, r14d
       call     [SpatialLab.Smoke.SmokeField:AdaptiveRate(SpatialLab.Smoke.SmokeField+Node,SpatialLab.Smoke.SmokeField+Node,bool,double,double):double:this]
       vmovaps  xmm8, xmm0
       jmp      G_M000_IG10

G_M000_IG26:                ;; offset=0x0374
       call     CORINFO_HELP_OVERFLOW
       int3

RWD00  	dq	3FD0000000000000h	;         0.25
RWD08  	dq	3FF0000000000000h	;            1
RWD16  	dq	3FC3333333333333h	;         0.15
RWD24  	dq	3FA1EB851EB851ECh	;        0.035
RWD32  	dq	7FFFFFFFFFFFFFFFh, 7FFFFFFFFFFFFFFFh
RWD48  	dq	3FAEB851EB851EB8h	;         0.06
RWD56  	dq	4030000000000000h	;           16
RWD64  	dq	0000000000000001h
RWD72  	dq	3FF8000000000000h	;          1.5
RWD80  	dq	3FB70A3D70A3D70Ah	;         0.09
RWD88  	dq	3FCC28F5C28F5C29h	;         0.22

; Total bytes of code 890

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Instrumented Tier0)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Instrumented Tier0 code
; rbp based frame
; fully interruptible
; compiling with minopt

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       sub      rsp, 736
       lea      rbp, [rsp+0x2E0]
       xor      eax, eax
       mov      qword ptr [rbp-0x2B8], rax
       vxorps   xmm4, xmm4, xmm4
       mov      rax, -624

G_M000_IG117:                ;; offset=0x0027
       vmovdqa  xmmword ptr [rbp+rax-0x40], xmm4
       vmovdqa  xmmword ptr [rbp+rax-0x30], xmm4
       vmovdqa  xmmword ptr [rbp+rax-0x20], xmm4
       add      rax, 48
       jne      SHORT G_M000_IG117
       mov      qword ptr [rbp-0x40], rax
       mov      gword ptr [rbp+0x10], rcx

G_M000_IG02:                ;; offset=0x0047
       mov      dword ptr [rbp-0x1EC], 0x3E8
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG03:                ;; offset=0x0066
       jmp      SHORT G_M000_IG05

G_M000_IG04:                ;; offset=0x0068
       mov      rcx, 0x7FF9E8D21D70
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      byte  ptr [rax+0x59], 0

G_M000_IG05:                ;; offset=0x008F
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG07

G_M000_IG06:                ;; offset=0x00A6
       lea      rcx, [rbp-0x1EC]
       mov      edx, 27
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG07:                ;; offset=0x00B9
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      SHORT G_M000_IG04

G_M000_IG08:                ;; offset=0x00D1
       call     G_M000_IG95
       nop

G_M000_IG09:                ;; offset=0x00D7
       xor      eax, eax
       mov      dword ptr [rbp-0x54], eax
       jmp      G_M000_IG27

G_M000_IG10:                ;; offset=0x00E1
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x88]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.SortedList`2[int,System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:get_Values():System.Collections.Generic.IList`1[System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:this]
       mov      gword ptr [rbp-0x1C8], rax
       mov      rcx, gword ptr [rbp-0x1C8]
       mov      rdx, 0x7FF9E8D21D78
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1C8]
       mov      gword ptr [rbp-0x1F8], rax
       mov      rcx, gword ptr [rbp-0x1F8]
       lea      rdx, [rbp-0x180]
       mov      r8d, dword ptr [rbp-0x54]
       mov      r11, 0x7FF9E87E0320
       call     [r11]System.Collections.Generic.IList`1[System.ValueTuple`2[SpatialLab.Smoke.Site,double]]:get_Item(int):System.ValueTuple`2[SpatialLab.Smoke.Site,double]:this
       mov      rax, qword ptr [rbp-0x178]
       mov      qword ptr [rbp-0x68], rax
       mov      eax, dword ptr [rbp-0x170]
       mov      dword ptr [rbp-0x60], eax
       vmovsd   xmm0, qword ptr [rbp-0x180]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG11
       je       G_M000_IG26

G_M000_IG11:                ;; offset=0x0169
       mov      rax, qword ptr [rbp-0x68]
       mov      qword ptr [rbp-0x208], rax
       mov      eax, dword ptr [rbp-0x60]
       mov      dword ptr [rbp-0x200], eax
       lea      rdx, [rbp-0x208]
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8d, 1
       call     [SpatialLab.Smoke.SmokeField:Touch(SpatialLab.Smoke.Site,bool):this]
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x27C], 3
       jne      SHORT G_M000_IG12
       mov      dword ptr [rbp-0x6C], -4
       jmp      G_M000_IG22

G_M000_IG12:                ;; offset=0x01AD
       mov      rcx, 0x7FF9E8D21E80
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG26

G_M000_IG13:                ;; offset=0x01C1
       mov      dword ptr [rbp-0x70], -4
       jmp      G_M000_IG19

G_M000_IG14:                ;; offset=0x01CD
       mov      dword ptr [rbp-0x74], -4
       jmp      G_M000_IG16

G_M000_IG15:                ;; offset=0x01D9
       mov      rcx, 0x7FF9E8D21E84
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x68]
       call     [SpatialLab.Smoke.Site:get_X():int:this]
       add      eax, dword ptr [rbp-0x6C]
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x184], eax
       lea      rcx, [rbp-0x68]
       call     [SpatialLab.Smoke.Site:get_Y():int:this]
       add      eax, dword ptr [rbp-0x70]
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x188], eax
       xor      eax, eax
       mov      qword ptr [rbp-0x198], rax
       mov      dword ptr [rbp-0x190], eax
       lea      rcx, [rbp-0x68]
       call     [SpatialLab.Smoke.Site:get_Z():int:this]
       add      eax, dword ptr [rbp-0x74]
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x20C], eax
       mov      r9d, dword ptr [rbp-0x20C]
       lea      rcx, [rbp-0x198]
       mov      edx, dword ptr [rbp-0x184]
       mov      r8d, dword ptr [rbp-0x188]
       call     [SpatialLab.Smoke.Site:.ctor(int,int,int):this]
       mov      rax, qword ptr [rbp-0x198]
       mov      qword ptr [rbp-0x220], rax
       mov      eax, dword ptr [rbp-0x190]
       mov      dword ptr [rbp-0x218], eax
       lea      rdx, [rbp-0x220]
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8d, 1
       call     [SpatialLab.Smoke.SmokeField:Touch(SpatialLab.Smoke.Site,bool):this]
       mov      eax, dword ptr [rbp-0x74]
       add      eax, 4
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x74], eax

G_M000_IG16:                ;; offset=0x02A3
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG18

G_M000_IG17:                ;; offset=0x02BA
       lea      rcx, [rbp-0x1EC]
       mov      edx, 180
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG18:                ;; offset=0x02CD
       cmp      dword ptr [rbp-0x74], 4
       jle      G_M000_IG15
       mov      rcx, 0x7FF9E8D21E88
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x70]
       add      eax, 4
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x70], eax

G_M000_IG19:                ;; offset=0x02F5
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG21

G_M000_IG20:                ;; offset=0x030C
       lea      rcx, [rbp-0x1EC]
       mov      edx, 191
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG21:                ;; offset=0x031F
       cmp      dword ptr [rbp-0x70], 4
       jle      G_M000_IG14
       mov      rcx, 0x7FF9E8D21E8C
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x6C]
       add      eax, 4
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x6C], eax

G_M000_IG22:                ;; offset=0x0347
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG24

G_M000_IG23:                ;; offset=0x035E
       lea      rcx, [rbp-0x1EC]
       mov      edx, 200
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG24:                ;; offset=0x0371
       cmp      dword ptr [rbp-0x6C], 4
       jle      G_M000_IG13

G_M000_IG25:                ;; offset=0x037B
       mov      rcx, 0x7FF9E8D21E90
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG26:                ;; offset=0x038A
       mov      rcx, 0x7FF9E8D21E94
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x54]
       add      eax, 1
       jo       G_M000_IG94
       mov      dword ptr [rbp-0x54], eax

G_M000_IG27:                ;; offset=0x03A8
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG29

G_M000_IG28:                ;; offset=0x03BF
       lea      rcx, [rbp-0x1EC]
       mov      edx, 208
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG29:                ;; offset=0x03D2
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Sources():int:this]
       cmp      eax, dword ptr [rbp-0x54]
       jg       G_M000_IG10
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x274], 16
       jle      G_M000_IG45
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG30:                ;; offset=0x0415
       jmp      G_M000_IG41

G_M000_IG31:                ;; offset=0x041A
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0x80], rax
       mov      rax, gword ptr [rbp-0x80]
       vmovsd   xmm0, qword ptr [rax+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG33
       jne      SHORT G_M000_IG33
       mov      rax, gword ptr [rbp-0x80]
       movzx    rax, byte  ptr [rax+0x59]
       test     eax, eax
       je       SHORT G_M000_IG34

G_M000_IG32:                ;; offset=0x0453
       mov      rcx, 0x7FF9E8D21E98
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG33:                ;; offset=0x0462
       xor      eax, eax
       mov      dword ptr [rbp-0x84], eax
       jmp      G_M000_IG37

G_M000_IG34:                ;; offset=0x046F
       mov      rcx, 0x7FF9E8D21E9C
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      G_M000_IG41

G_M000_IG35:                ;; offset=0x0483
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG36:                ;; offset=0x0489
       mov      rcx, 0x7FF9E8D21EA0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0x80]
       mov      r9d, dword ptr [rax+0x50]
       mov      rax, gword ptr [rbp-0x80]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x80]
       lea      rcx, bword ptr [rax+0x5C]
       lea      rdx, [rbp-0x98]
       mov      r8d, dword ptr [rbp-0x84]
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x1B0]
       lea      rcx, [rbp-0x98]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       mov      rax, qword ptr [rbp-0x1B0]
       mov      qword ptr [rbp-0x230], rax
       mov      eax, dword ptr [rbp-0x1A8]
       mov      dword ptr [rbp-0x228], eax
       lea      rdx, [rbp-0x230]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rdx, [rbp-0x98]
       mov      rax, gword ptr [rbp-0x80]
       cmp      byte  ptr [rax], al
       mov      rax, gword ptr [rbp-0x80]
       lea      rcx, bword ptr [rax+0x5C]
       mov      r8d, dword ptr [rbp-0x84]
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x1C0]
       lea      rcx, [rbp-0x98]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       mov      rax, qword ptr [rbp-0x1C0]
       mov      qword ptr [rbp-0x240], rax
       mov      eax, dword ptr [rbp-0x1B8]
       mov      dword ptr [rbp-0x238], eax
       lea      rdx, [rbp-0x240]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      eax, dword ptr [rbp-0x84]
       add      eax, 1
       jo       G_M000_IG35
       mov      dword ptr [rbp-0x84], eax

G_M000_IG37:                ;; offset=0x0589
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG39

G_M000_IG38:                ;; offset=0x05A0
       lea      rcx, [rbp-0x1EC]
       mov      edx, 370
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG39:                ;; offset=0x05B3
       cmp      dword ptr [rbp-0x84], 3
       jl       G_M000_IG36

G_M000_IG40:                ;; offset=0x05C0
       mov      rcx, 0x7FF9E8D21EA4
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG41:                ;; offset=0x05CF
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG43

G_M000_IG42:                ;; offset=0x05E6
       lea      rcx, [rbp-0x1EC]
       mov      edx, 375
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG43:                ;; offset=0x05F9
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG31
       mov      rcx, 0x7FF9E8D21EA8
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG44:                ;; offset=0x0625
       call     G_M000_IG98
       nop

G_M000_IG45:                ;; offset=0x062B
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      eax, eax
       mov      dword ptr [rbp-0x9C], eax

G_M000_IG46:                ;; offset=0x063D
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG48

G_M000_IG47:                ;; offset=0x0654
       lea      rcx, [rbp-0x1EC]
       mov      edx, 412
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG48:                ;; offset=0x0667
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Start():long:this]
       mov      qword ptr [rbp-0xB0], rax
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG49:                ;; offset=0x0697
       jmp      G_M000_IG51

G_M000_IG50:                ;; offset=0x069C
       mov      rcx, 0x7FF9E8D21EB0
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0xB8], rax
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rax+0x28]
       mov      rax, gword ptr [rbp-0xB8]
       vdivsd   xmm0, xmm0, qword ptr [rax+0x18]
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   qword ptr [rax+0x30], xmm0
       xor      eax, eax
       mov      qword ptr [rbp-0xC0], rax
       mov      rax, gword ptr [rbp-0xB8]
       xor      ecx, ecx
       mov      qword ptr [rax+0x48], rcx
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x40], xmm0
       mov      rax, gword ptr [rbp-0xB8]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x38], xmm0
       xor      eax, eax
       mov      dword ptr [rbp-0xC4], eax
       mov      rax, gword ptr [rbp-0xB8]
       mov      byte  ptr [rax+0x5A], 0
       mov      rax, gword ptr [rbp-0xB8]
       mov      ecx, dword ptr [rbp-0xC4]
       mov      byte  ptr [rax+0x57], cl
       mov      rax, gword ptr [rbp-0xB8]
       mov      ecx, dword ptr [rbp-0xC4]
       mov      byte  ptr [rax+0x58], cl

G_M000_IG51:                ;; offset=0x0759
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG53

G_M000_IG52:                ;; offset=0x0770
       lea      rcx, [rbp-0x1EC]
       mov      edx, 543
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG53:                ;; offset=0x0783
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG50

G_M000_IG54:                ;; offset=0x079F
       call     G_M000_IG101
       nop

G_M000_IG55:                ;; offset=0x07A5
       xor      eax, eax
       mov      qword ptr [rbp-0xC0], rax
       mov      rax, gword ptr [rbp+0x10]
       xor      ecx, ecx
       mov      qword ptr [rax+0x130], rcx
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x128], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x120], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x118], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x110], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x108], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0x100], xmm0
       mov      rax, gword ptr [rbp+0x10]
       vmovsd   xmm0, qword ptr [rbp-0xC0]
       vmovsd   qword ptr [rax+0xF8], xmm0
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Evaluations():long:this]
       mov      qword ptr [rbp-0x1A0], rax
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Links():int:this]
       cdqe
       add      rax, qword ptr [rbp-0x1A0]
       jo       G_M000_IG94
       mov      qword ptr [rbp-0x248], rax
       mov      rdx, qword ptr [rbp-0x248]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:set_Evaluations(long):this]
       xor      eax, eax
       mov      qword ptr [rbp-0xA8], rax
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x250], 1
       jne      G_M000_IG64
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:EnumerateFaces():System.Collections.Generic.IEnumerable`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp-0x1D0], rax
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      rdx, 0x7FF9E8D21EB8
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1D0]
       mov      gword ptr [rbp-0x250], rax
       mov      rcx, gword ptr [rbp-0x250]
       mov      r11, 0x7FF9E87E0328
       call     [r11]System.Collections.Generic.IEnumerable`1[SpatialLab.Smoke.SmokeField+Face]:GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this
       mov      gword ptr [rbp-0xD0], rax

G_M000_IG56:                ;; offset=0x08E5
       jmp      G_M000_IG60

G_M000_IG57:                ;; offset=0x08EA
       mov      rcx, 0x7FF9E8D21FC0
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0xD0]
       mov      gword ptr [rbp-0x1D8], rax
       mov      rcx, gword ptr [rbp-0x1D8]
       mov      rdx, 0x7FF9E8D21FC8
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1D8]
       mov      gword ptr [rbp-0x258], rax
       mov      rcx, gword ptr [rbp-0x258]
       lea      rdx, [rbp-0xF8]
       mov      r11, 0x7FF9E87E0338
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this

G_M000_IG58:                ;; offset=0x0946
       vmovdqu  ymm0, ymmword ptr [rbp-0xF8]
       vmovdqu32 ymmword ptr [rbp-0x280], ymm0
       mov      rax, qword ptr [rbp-0xD8]
       mov      qword ptr [rbp-0x260], rax

G_M000_IG59:                ;; offset=0x0963
       lea      rdx, [rbp-0x280]
       lea      r8, [rbp-0xA8]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]

G_M000_IG60:                ;; offset=0x097B
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG62

G_M000_IG61:                ;; offset=0x0992
       lea      rcx, [rbp-0x1EC]
       mov      edx, 732
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG62:                ;; offset=0x09A5
       mov      rax, gword ptr [rbp-0xD0]
       mov      gword ptr [rbp-0x1E0], rax
       mov      rcx, gword ptr [rbp-0x1E0]
       mov      rdx, 0x7FF9E8D220D0
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1E0]
       mov      gword ptr [rbp-0x288], rax
       mov      rcx, gword ptr [rbp-0x288]
       mov      r11, 0x7FF9E87E0330
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       jne      G_M000_IG57

G_M000_IG63:                ;; offset=0x09F3
       call     G_M000_IG104
       jmp      G_M000_IG73

G_M000_IG64:                ;; offset=0x09FD
       lea      rdx, [rbp-0x130]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x28]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[SpatialLab.Smoke.SmokeField+Face]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:this]
       nop

G_M000_IG65:                ;; offset=0x0A15
       jmp      SHORT G_M000_IG69

G_M000_IG66:                ;; offset=0x0A17
       mov      rcx, 0x7FF9E8D222EC
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rdx, [rbp-0x158]
       lea      rcx, [rbp-0x130]
       call     [System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this]

G_M000_IG67:                ;; offset=0x0A3A
       vmovdqu  ymm0, ymmword ptr [rbp-0x158]
       vmovdqu  ymmword ptr [rbp-0x2B8], ymm0
       mov      rax, qword ptr [rbp-0x138]
       mov      qword ptr [rbp-0x298], rax

G_M000_IG68:                ;; offset=0x0A58
       lea      rdx, [rbp-0x2B8]
       lea      r8, [rbp-0xA8]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]

G_M000_IG69:                ;; offset=0x0A70
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG71

G_M000_IG70:                ;; offset=0x0A87
       lea      rcx, [rbp-0x1EC]
       mov      edx, 789
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG71:                ;; offset=0x0A9A
       lea      rcx, [rbp-0x130]
       call     [System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG66
       mov      rcx, 0x7FF9E8D222F0
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG72:                ;; offset=0x0ABF
       call     G_M000_IG108
       nop

G_M000_IG73:                ;; offset=0x0AC5
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8, qword ptr [rbp-0xB0]
       mov      edx, 3
       call     [SpatialLab.Smoke.SmokeField:End(int,long):this]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:Start():long:this]
       mov      qword ptr [rbp-0xB0], rax
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:Clear():this]
       mov      rax, gword ptr [rbp+0x10]
       cmp      dword ptr [rax+0x27C], 2
       jne      G_M000_IG82
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x10]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG74:                ;; offset=0x0B22
       jmp      G_M000_IG78

G_M000_IG75:                ;; offset=0x0B27
       mov      rcx, 0x7FF9E8D222F8
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      SHORT G_M000_IG78

G_M000_IG76:                ;; offset=0x0B38
       mov      rcx, 0x7FF9E8D222FC
       call     CORINFO_HELP_COUNTPROFILE32
       jmp      SHORT G_M000_IG78

G_M000_IG77:                ;; offset=0x0B49
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0x160], rax
       mov      rax, gword ptr [rbp-0x160]
       cmp      dword ptr [rax+0x50], 1
       jle      SHORT G_M000_IG75
       mov      rcx, gword ptr [rbp-0x160]
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG76
       mov      rcx, 0x7FF9E8D22300
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       mov      rdx, gword ptr [rbp-0x160]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:Add(System.__Canon):this]

G_M000_IG78:                ;; offset=0x0BA8
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG80

G_M000_IG79:                ;; offset=0x0BBF
       lea      rcx, [rbp-0x1EC]
       mov      edx, 906
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG80:                ;; offset=0x0BD2
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      G_M000_IG77
       mov      rcx, 0x7FF9E8D22304
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG81:                ;; offset=0x0BFE
       call     G_M000_IG111
       nop

G_M000_IG82:                ;; offset=0x0C04
       mov      rcx, gword ptr [rbp+0x10]
       mov      r8, qword ptr [rbp-0xB0]
       mov      edx, 2
       call     [SpatialLab.Smoke.SmokeField:End(int,long):this]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:get_Count():int:this]
       test     eax, eax
       je       SHORT G_M000_IG84
       cmp      dword ptr [rbp-0x9C], 2
       jne      SHORT G_M000_IG86

G_M000_IG83:                ;; offset=0x0C37
       mov      rcx, 0x7FF9E8D2230C
       call     CORINFO_HELP_COUNTPROFILE32

G_M000_IG84:                ;; offset=0x0C46
       mov      rcx, 0x7FF9E8D22310
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:get_Transfers():long:this]
       add      rax, qword ptr [rbp-0xA8]
       jo       G_M000_IG94
       mov      qword ptr [rbp-0x2C0], rax
       mov      rdx, qword ptr [rbp-0x2C0]
       mov      rcx, gword ptr [rbp+0x10]
       call     [SpatialLab.Smoke.SmokeField:set_Transfers(long):this]
       nop

G_M000_IG85:                ;; offset=0x0C85
       vzeroupper
       add      rsp, 736
       pop      rbp
       ret

G_M000_IG86:                ;; offset=0x0C91
       lea      rdx, [rbp-0x50]
       mov      rax, gword ptr [rbp+0x10]
       mov      rcx, gword ptr [rax+0x20]
       cmp      dword ptr [rcx], ecx
       call     [System.Collections.Generic.List`1[System.__Canon]:GetEnumerator():System.Collections.Generic.List`1+Enumerator[System.__Canon]:this]
       nop

G_M000_IG87:                ;; offset=0x0CA6
       jmp      SHORT G_M000_IG89

G_M000_IG88:                ;; offset=0x0CA8
       mov      rcx, 0x7FF9E8D22314
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:get_Current():System.__Canon:this]
       mov      gword ptr [rbp-0x168], rax
       mov      rcx, gword ptr [rbp+0x10]
       mov      rdx, gword ptr [rbp-0x168]
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]

G_M000_IG89:                ;; offset=0x0CE3
       mov      eax, dword ptr [rbp-0x1EC]
       dec      eax
       mov      dword ptr [rbp-0x1EC], eax
       cmp      dword ptr [rbp-0x1EC], 0
       jg       SHORT G_M000_IG91

G_M000_IG90:                ;; offset=0x0CFA
       lea      rcx, [rbp-0x1EC]
       mov      edx, 0x3F2
       call     CORINFO_HELP_PATCHPOINT
       jmp      rax

G_M000_IG91:                ;; offset=0x0D0D
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:MoveNext():bool:this]
       test     eax, eax
       jne      SHORT G_M000_IG88

G_M000_IG92:                ;; offset=0x0D25
       call     G_M000_IG114
       nop

G_M000_IG93:                ;; offset=0x0D2B
       mov      rcx, 0x7FF9E8D2231C
       call     CORINFO_HELP_COUNTPROFILE32
       mov      eax, dword ptr [rbp-0x9C]
       add      eax, 1
       jo       SHORT G_M000_IG94
       mov      dword ptr [rbp-0x9C], eax
       jmp      G_M000_IG46

G_M000_IG94:                ;; offset=0x0D50
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG95:                ;; offset=0x0D56
       sub      rsp, 40

G_M000_IG96:                ;; offset=0x0D5A
       mov      rcx, 0x7FF9E8D21D74
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG97:                ;; offset=0x0D7E
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG98:                ;; offset=0x0D86
       sub      rsp, 40

G_M000_IG99:                ;; offset=0x0D8A
       mov      rcx, 0x7FF9E8D21EAC
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG100:                ;; offset=0x0DAE
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG101:                ;; offset=0x0DB6
       sub      rsp, 40

G_M000_IG102:                ;; offset=0x0DBA
       mov      rcx, 0x7FF9E8D21EB4
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG103:                ;; offset=0x0DDE
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG104:                ;; offset=0x0DE6
       sub      rsp, 40

G_M000_IG105:                ;; offset=0x0DEA
       cmp      gword ptr [rbp-0xD0], 0
       je       SHORT G_M000_IG106
       mov      rcx, 0x7FF9E8D221D8
       call     CORINFO_HELP_COUNTPROFILE32
       mov      rax, gword ptr [rbp-0xD0]
       mov      gword ptr [rbp-0x1E8], rax
       mov      rcx, gword ptr [rbp-0x1E8]
       mov      rdx, 0x7FF9E8D221E0
       call     CORINFO_HELP_CLASSPROFILE32
       mov      rax, gword ptr [rbp-0x1E8]
       mov      gword ptr [rbp-0x290], rax
       mov      rcx, gword ptr [rbp-0x290]
       mov      r11, 0x7FF9E87E0340
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG106:                ;; offset=0x0E49
       mov      rcx, 0x7FF9E8D222E8
       call     CORINFO_HELP_COUNTPROFILE32
       nop

G_M000_IG107:                ;; offset=0x0E59
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG108:                ;; offset=0x0E61
       sub      rsp, 40

G_M000_IG109:                ;; offset=0x0E65
       mov      rcx, 0x7FF9E8D222F4
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x130]
       call     [System.Collections.Generic.List`1+Enumerator[SpatialLab.Smoke.SmokeField+Face]:Dispose():this]
       nop

G_M000_IG110:                ;; offset=0x0E82
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG111:                ;; offset=0x0E8A
       sub      rsp, 40

G_M000_IG112:                ;; offset=0x0E8E
       mov      rcx, 0x7FF9E8D22308
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG113:                ;; offset=0x0EB2
       vzeroupper
       add      rsp, 40
       ret

G_M000_IG114:                ;; offset=0x0EBA
       sub      rsp, 40

G_M000_IG115:                ;; offset=0x0EBE
       mov      rcx, 0x7FF9E8D22318
       call     CORINFO_HELP_COUNTPROFILE32
       lea      rcx, [rbp-0x50]
       mov      rdx, 0x7FF9E8D0CF38
       call     [System.Collections.Generic.List`1+Enumerator[System.__Canon]:Dispose():this]
       nop

G_M000_IG116:                ;; offset=0x0EE2
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 3818

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x315
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 8
; 43 inlinees with PGO data; 205 single block inlinees; 36 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       mov      rax, qword ptr [rbp]
       push     rax
       sub      rsp, 128
       mov      qword ptr [rsp+0x368], r15
       mov      qword ptr [rsp+0x360], r14
       mov      qword ptr [rsp+0x358], r13
       mov      qword ptr [rsp+0x350], r12
       mov      qword ptr [rsp+0x348], rdi
       mov      qword ptr [rsp+0x340], rsi
       mov      qword ptr [rsp+0x338], rbx
       lea      rbp, [rsp+0x80]
       xor      eax, eax
       mov      qword ptr [rbp-0x58], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqa  xmmword ptr [rbp-0x50], xmm4
       mov      qword ptr [rbp-0x40], rax
       mov      rbx, gword ptr [rbp+0x300]
       mov      edi, dword ptr [rbp+0x254]
       mov      rsi, qword ptr [rbp+0x240]

G_M000_IG02:                ;; offset=0x0074
       mov      r14, gword ptr [rbp+0x1C0]
       mov      r15d, dword ptr [rbp+0x1C8]
       mov      r13d, dword ptr [rbp+0x1CC]

G_M000_IG03:                ;; offset=0x0089
       cmp      r15d, dword ptr [r14+0x14]
       jne      SHORT G_M000_IG07

G_M000_IG04:                ;; offset=0x008F
       cmp      r13d, dword ptr [r14+0x10]
       jae      G_M000_IG37
       mov      r8, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [r8+0x08]
       jae      G_M000_IG40
       mov      edx, r13d
       lea      rdx, [rdx+4*rdx]

G_M000_IG05:                ;; offset=0x00AE
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp+0x1F0], rcx

G_M000_IG06:                ;; offset=0x00C9
       inc      r13d
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1D0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG03

G_M000_IG07:                ;; offset=0x00E5
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG08:                ;; offset=0x00EC
       xor      esi, esi
       jmp      SHORT G_M000_IG10

G_M000_IG09:                ;; offset=0x00F0
       lea      rcx, [rbp-0x40]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x40]

G_M000_IG10:                ;; offset=0x0100
       mov      r13, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [r13+0x14]
       xor      r15d, r15d

G_M000_IG11:                ;; offset=0x010B
       cmp      r15d, dword ptr [r13+0x10]
       jae      SHORT G_M000_IG14
       mov      rcx, gword ptr [r13+0x08]
       cmp      r15d, dword ptr [rcx+0x08]
       jae      G_M000_IG40
       mov      eax, r15d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r15d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      ecx, ecx
       mov      qword ptr [r12+0x48], rcx

G_M000_IG12:                ;; offset=0x0146
       mov      qword ptr [r12+0x40], rcx

G_M000_IG13:                ;; offset=0x014B
       mov      qword ptr [r12+0x38], rcx
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG11

G_M000_IG14:                ;; offset=0x0160
       xor      ecx, ecx
       mov      qword ptr [rbx+0x130], rcx

G_M000_IG15:                ;; offset=0x0169
       mov      qword ptr [rbx+0x128], rcx

G_M000_IG16:                ;; offset=0x0170
       mov      qword ptr [rbx+0x120], rcx

G_M000_IG17:                ;; offset=0x0177
       mov      qword ptr [rbx+0x118], rcx

G_M000_IG18:                ;; offset=0x017E
       mov      qword ptr [rbx+0x110], rcx

G_M000_IG19:                ;; offset=0x0185
       mov      qword ptr [rbx+0x108], rcx

G_M000_IG20:                ;; offset=0x018C
       mov      qword ptr [rbx+0x100], rcx

G_M000_IG21:                ;; offset=0x0193
       mov      qword ptr [rbx+0xF8], rcx
       mov      rcx, qword ptr [rbx+0x1C8]
       mov      rax, gword ptr [rbx+0x28]
       mov      eax, dword ptr [rax+0x10]
       add      eax, dword ptr [rbx+0x254]
       jo       G_M000_IG41
       cdqe
       add      rcx, rax
       jo       G_M000_IG41
       mov      qword ptr [rbx+0x1C8], rcx
       xor      ecx, ecx
       mov      qword ptr [rbp+0x248], rcx
       cmp      dword ptr [rbx+0x250], 1
       jne      G_M000_IG36
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       mov      rcx, r14
       mov      edx, -2
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:.ctor(int):this]
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r14
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp+0x220], rax

G_M000_IG22:                ;; offset=0x0218
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E03B0
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG23
       lea      rdx, [rbp+0x1F8]
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E03B8
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1F8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG22

G_M000_IG23:                ;; offset=0x0264
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E03C0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG24:                ;; offset=0x0278
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG25
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 3
       jbe      G_M000_IG40
       add      r14, 40
       mov      r15, qword ptr [r14]
       lea      rcx, [rbp-0x48]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0x48]
       sub      rcx, rsi
       jo       G_M000_IG41
       add      rcx, r15
       jo       G_M000_IG41
       mov      qword ptr [r14], rcx

G_M000_IG25:                ;; offset=0x02BF
       cmp      byte  ptr [rbx+0x294], 0
       jne      SHORT G_M000_IG26
       xor      esi, esi
       jmp      SHORT G_M000_IG27

G_M000_IG26:                ;; offset=0x02CC
       lea      rcx, [rbp-0x50]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x50]

G_M000_IG27:                ;; offset=0x02DC
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      r8d, dword ptr [rcx+0x10]
       xor      edx, edx
       mov      dword ptr [rcx+0x10], edx
       test     r8d, r8d
       jle      SHORT G_M000_IG28
       mov      rcx, gword ptr [rcx+0x08]
       xor      edx, edx
       call     [System.Array:Clear(System.Array,int,int)]

G_M000_IG28:                ;; offset=0x02FD
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG32
       mov      r13, gword ptr [rbx+0x10]
       mov      r14d, dword ptr [r13+0x14]
       xor      r15d, r15d
       jmp      SHORT G_M000_IG31

G_M000_IG29:                ;; offset=0x0317
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG31
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       jbe      SHORT G_M000_IG30
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG31

G_M000_IG30:                ;; offset=0x0350
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]

G_M000_IG31:                ;; offset=0x0359
       cmp      r14d, dword ptr [r13+0x14]
       jne      G_M000_IG07
       cmp      r15d, dword ptr [r13+0x10]
       jae      SHORT G_M000_IG32
       mov      rcx, gword ptr [r13+0x08]
       cmp      r15d, dword ptr [rcx+0x08]
       jae      G_M000_IG40
       mov      eax, r15d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r15d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG31
       jmp      SHORT G_M000_IG29

G_M000_IG32:                ;; offset=0x038C
       cmp      byte  ptr [rbx+0x294], 0
       je       SHORT G_M000_IG33
       mov      r13, gword ptr [rbx+0x98]
       cmp      dword ptr [r13+0x08], 2
       jbe      G_M000_IG40
       add      r13, 32
       mov      r14, qword ptr [r13]
       lea      rcx, [rbp-0x58]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0x58]
       sub      rcx, rsi
       jo       G_M000_IG41
       add      rcx, r14
       jo       G_M000_IG41
       mov      qword ptr [r13], rcx

G_M000_IG33:                ;; offset=0x03D5
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       je       G_M000_IG38
       cmp      edi, 2
       je       G_M000_IG38
       mov      r13, gword ptr [rbx+0x20]
       mov      r14d, dword ptr [r13+0x14]
       xor      r15d, r15d

G_M000_IG34:                ;; offset=0x03F7
       cmp      r14d, dword ptr [r13+0x14]
       jne      G_M000_IG07
       cmp      r15d, dword ptr [r13+0x10]
       jae      SHORT G_M000_IG35
       mov      rcx, gword ptr [r13+0x08]
       cmp      r15d, dword ptr [rcx+0x08]
       jae      G_M000_IG40
       mov      edx, r15d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r15d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       jmp      SHORT G_M000_IG34

G_M000_IG35:                ;; offset=0x042E
       add      edi, 1
       jo       SHORT G_M000_IG41
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG09
       jmp      G_M000_IG08

G_M000_IG36:                ;; offset=0x044E
       mov      r14, gword ptr [rbx+0x28]
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      G_M000_IG03

G_M000_IG37:                ;; offset=0x045E
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       vmovdqu  xmmword ptr [rbp+0x1E8], xmm0
       jmp      G_M000_IG24

G_M000_IG38:                ;; offset=0x0477
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp+0x248]
       jo       SHORT G_M000_IG41
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG39:                ;; offset=0x048E
       vzeroupper
       add      rsp, 824
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG40:                ;; offset=0x04A5
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG41:                ;; offset=0x04AB
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG42:                ;; offset=0x04B1
       sub      rsp, 40

G_M000_IG43:                ;; offset=0x04B5
       cmp      gword ptr [rbp+0x220], 0
       je       SHORT G_M000_IG45

G_M000_IG44:                ;; offset=0x04BF
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E03C0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG45:                ;; offset=0x04D3
       nop

G_M000_IG46:                ;; offset=0x04D4
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 1244

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x21f
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 8
; 44 inlinees with PGO data; 209 single block inlinees; 36 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       mov      rax, qword ptr [rbp]
       push     rax
       sub      rsp, 128
       mov      qword ptr [rsp+0x368], r15
       mov      qword ptr [rsp+0x360], r14
       mov      qword ptr [rsp+0x358], r13
       mov      qword ptr [rsp+0x350], r12
       mov      qword ptr [rsp+0x348], rdi
       mov      qword ptr [rsp+0x340], rsi
       mov      qword ptr [rsp+0x338], rbx
       lea      rbp, [rsp+0x80]
       xor      eax, eax
       mov      qword ptr [rbp-0x58], rax
       vxorps   xmm4, xmm4, xmm4
       vmovdqa  xmmword ptr [rbp-0x50], xmm4
       mov      qword ptr [rbp-0x40], rax
       mov      rbx, gword ptr [rbp+0x300]
       mov      edi, dword ptr [rbp+0x254]
       mov      rsi, qword ptr [rbp+0x240]

G_M000_IG02:                ;; offset=0x0074
       mov      r14, gword ptr [rbp+0x2A0]
       mov      r15d, dword ptr [rbp+0x2B0]
       mov      r13d, dword ptr [rbp+0x2B4]

G_M000_IG03:                ;; offset=0x0089
       cmp      r15d, dword ptr [r14+0x14]
       jne      G_M000_IG20

G_M000_IG04:                ;; offset=0x0093
       cmp      r13d, dword ptr [r14+0x10]
       jae      SHORT G_M000_IG08

G_M000_IG05:                ;; offset=0x0099
       mov      r8, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [r8+0x08]
       jae      G_M000_IG58
       mov      edx, r13d
       mov      r12, gword ptr [r8+8*rdx+0x10]
       inc      r13d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      r8d, r8d
       mov      qword ptr [r12+0x48], r8

G_M000_IG06:                ;; offset=0x00CF
       mov      qword ptr [r12+0x40], r8

G_M000_IG07:                ;; offset=0x00D4
       mov      qword ptr [r12+0x38], r8
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       jmp      SHORT G_M000_IG03

G_M000_IG08:                ;; offset=0x00E9
       xor      r8d, r8d
       mov      qword ptr [rbx+0x130], r8

G_M000_IG09:                ;; offset=0x00F3
       mov      qword ptr [rbx+0x128], r8

G_M000_IG10:                ;; offset=0x00FA
       mov      qword ptr [rbx+0x120], r8

G_M000_IG11:                ;; offset=0x0101
       mov      qword ptr [rbx+0x118], r8

G_M000_IG12:                ;; offset=0x0108
       mov      qword ptr [rbx+0x110], r8

G_M000_IG13:                ;; offset=0x010F
       mov      qword ptr [rbx+0x108], r8

G_M000_IG14:                ;; offset=0x0116
       mov      qword ptr [rbx+0x100], r8

G_M000_IG15:                ;; offset=0x011D
       mov      qword ptr [rbx+0xF8], r8
       mov      r8, qword ptr [rbx+0x1C8]
       mov      r14, gword ptr [rbx+0x28]
       mov      edx, dword ptr [r14+0x10]
       add      edx, dword ptr [rbx+0x254]
       jo       G_M000_IG59
       movsxd   rdx, edx
       add      r8, rdx
       jo       G_M000_IG59
       mov      qword ptr [rbx+0x1C8], r8
       xor      r8d, r8d
       mov      qword ptr [rbp+0x248], r8
       cmp      dword ptr [rbx+0x250], 1
       je       SHORT G_M000_IG21

G_M000_IG16:                ;; offset=0x0165
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d

G_M000_IG17:                ;; offset=0x016C
       cmp      r13d, dword ptr [r14+0x10]
       jae      G_M000_IG46
       mov      r8, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [r8+0x08]
       jae      G_M000_IG58
       lea      rdx, [r13+4*r13]

G_M000_IG18:                ;; offset=0x0189
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp+0x1F0], rcx

G_M000_IG19:                ;; offset=0x01A4
       inc      r13d
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1D0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       cmp      r15d, dword ptr [r14+0x14]
       je       SHORT G_M000_IG17

G_M000_IG20:                ;; offset=0x01C4
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG21:                ;; offset=0x01CB
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      r12, rax
       mov      rcx, r12
       mov      edx, -2
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:.ctor(int):this]
       lea      rcx, bword ptr [r12+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp+0x220], rax

G_M000_IG22:                ;; offset=0x0208
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0450
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG24

G_M000_IG23:                ;; offset=0x0220
       lea      rdx, [rbp+0x1F8]
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0458
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1F8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG22

G_M000_IG24:                ;; offset=0x0254
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0460
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG25:                ;; offset=0x0268
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG47

G_M000_IG26:                ;; offset=0x0275
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG48
       xor      esi, esi

G_M000_IG27:                ;; offset=0x0284
       mov      rdx, gword ptr [rbx+0x20]
       inc      dword ptr [rdx+0x14]
       mov      ecx, dword ptr [rdx+0x10]
       xor      eax, eax
       mov      dword ptr [rdx+0x10], eax
       test     ecx, ecx
       jle      SHORT G_M000_IG29
       mov      rdx, gword ptr [rdx+0x08]
       test     rdx, rdx
       je       G_M000_IG49
       lea      rax, bword ptr [rdx+0x10]
       xor      r8d, r8d
       mov      r10, qword ptr [rdx]
       cmp      dword ptr [r10+0x04], 24
       jne      G_M000_IG50

G_M000_IG28:                ;; offset=0x02B9
       mov      r9d, r8d
       neg      r9d
       test     r8d, r8d
       jg       G_M000_IG51
       test     r9d, r9d
       jl       G_M000_IG51
       lea      r8d, [r9+rcx]
       cmp      r8d, dword ptr [rdx+0x08]
       ja       G_M000_IG51
       movzx    rdx, word  ptr [r10]
       mov      r8d, r9d
       imul     r8, rdx
       add      r8, rax
       mov      ecx, ecx
       imul     rdx, rcx
       test     dword ptr [r10], 0x1000000
       je       G_M000_IG52
       shr      rdx, 3
       mov      rcx, r8
       call     [System.SpanHelpers:ClearWithReferences(byref,nuint)]

G_M000_IG29:                ;; offset=0x030D
       cmp      dword ptr [rbx+0x27C], 2
       jne      G_M000_IG37

G_M000_IG30:                ;; offset=0x031A
       mov      r14, gword ptr [rbx+0x10]
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      SHORT G_M000_IG32

G_M000_IG31:                ;; offset=0x0327
       cmp      r15d, dword ptr [r14+0x14]
       jne      G_M000_IG20

G_M000_IG32:                ;; offset=0x0331
       cmp      r13d, dword ptr [r14+0x10]
       jae      SHORT G_M000_IG37

G_M000_IG33:                ;; offset=0x0337
       mov      rcx, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [rcx+0x08]
       jae      G_M000_IG58
       mov      eax, r13d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r13d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG31

G_M000_IG34:                ;; offset=0x0358
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG31

G_M000_IG35:                ;; offset=0x0365
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       mov      r8d, dword ptr [rdx+0x08]
       cmp      r8d, eax
       jbe      G_M000_IG53

G_M000_IG36:                ;; offset=0x0380
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG31

G_M000_IG37:                ;; offset=0x0399
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG54

G_M000_IG38:                ;; offset=0x03A6
       mov      r14, gword ptr [rbx+0x20]
       cmp      dword ptr [r14+0x10], 0
       jne      G_M000_IG55

G_M000_IG39:                ;; offset=0x03B5
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp+0x248]
       jo       G_M000_IG59
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG40:                ;; offset=0x03D0
       vzeroupper
       add      rsp, 824
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG41:                ;; offset=0x03E7
       cmp      r13d, dword ptr [r14+0x10]
       jae      G_M000_IG57

G_M000_IG42:                ;; offset=0x03F1
       mov      rcx, gword ptr [r14+0x08]
       cmp      r13d, dword ptr [rcx+0x08]
       jae      G_M000_IG58
       mov      edx, r13d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r13d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      r15d, dword ptr [r14+0x14]
       je       SHORT G_M000_IG41
       jmp      G_M000_IG20

G_M000_IG43:                ;; offset=0x0421
       xor      esi, esi
       jmp      SHORT G_M000_IG45

G_M000_IG44:                ;; offset=0x0425
       lea      rcx, [rbp-0x40]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x40]

G_M000_IG45:                ;; offset=0x0435
       mov      r14, gword ptr [rbx+0x10]
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      G_M000_IG03

G_M000_IG46:                ;; offset=0x0445
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       vmovdqu  xmmword ptr [rbp+0x1E8], xmm0
       jmp      G_M000_IG25

G_M000_IG47:                ;; offset=0x045E
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 3
       jbe      G_M000_IG58
       add      r14, 40
       mov      r15, qword ptr [r14]
       lea      rcx, [rbp-0x48]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0x48]
       sub      rcx, rsi
       jo       G_M000_IG59
       add      rcx, r15
       jo       G_M000_IG59
       mov      qword ptr [r14], rcx
       jmp      G_M000_IG26

G_M000_IG48:                ;; offset=0x04A1
       lea      rcx, [rbp-0x50]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rsi, qword ptr [rbp-0x50]
       jmp      G_M000_IG27

G_M000_IG49:                ;; offset=0x04B6
       mov      ecx, 2
       call     [System.ThrowHelper:ThrowArgumentNullException(int)]
       int3

G_M000_IG50:                ;; offset=0x04C2
       mov      r9d, dword ptr [r10+0x04]
       add      r9d, -24
       shr      r9d, 3
       movsxd   r8, r9d
       mov      r8d, dword ptr [rax+4*r8]
       shl      r9d, 3
       movsxd   r9, r9d
       add      rax, r9
       jmp      G_M000_IG28

G_M000_IG51:                ;; offset=0x04E4
       call     [System.ThrowHelper:ThrowIndexOutOfRangeException()]
       int3

G_M000_IG52:                ;; offset=0x04EB
       mov      rcx, r8
       call     [System.SpanHelpers:ClearWithoutReferences(byref,nuint)]
       jmp      G_M000_IG29

G_M000_IG53:                ;; offset=0x04F9
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG31

G_M000_IG54:                ;; offset=0x0507
       mov      r14, gword ptr [rbx+0x98]
       cmp      dword ptr [r14+0x08], 2
       jbe      SHORT G_M000_IG58
       add      r14, 32
       mov      r15, qword ptr [r14]
       lea      rcx, [rbp-0x58]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0x58]
       sub      rcx, rsi
       jo       SHORT G_M000_IG59
       add      rcx, r15
       jo       SHORT G_M000_IG59
       mov      qword ptr [r14], rcx
       jmp      G_M000_IG38

G_M000_IG55:                ;; offset=0x053E
       cmp      edi, 2
       je       G_M000_IG39

G_M000_IG56:                ;; offset=0x0547
       mov      r15d, dword ptr [r14+0x14]
       xor      r13d, r13d
       jmp      G_M000_IG41

G_M000_IG57:                ;; offset=0x0553
       add      edi, 1
       jo       SHORT G_M000_IG59
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG44
       jmp      G_M000_IG43

G_M000_IG58:                ;; offset=0x0573
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG59:                ;; offset=0x0579
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG60:                ;; offset=0x057F
       sub      rsp, 40

G_M000_IG61:                ;; offset=0x0583
       cmp      gword ptr [rbp+0x220], 0
       je       SHORT G_M000_IG63

G_M000_IG62:                ;; offset=0x058D
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E0460
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG63:                ;; offset=0x05A1
       nop

G_M000_IG64:                ;; offset=0x05A2
       vzeroupper
       add      rsp, 40
       ret

; Total bytes of code 1450

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1-OSR)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1-OSR code
; OSR variant for entry point 0x1b
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 8
; 44 inlinees with PGO data; 209 single block inlinees; 36 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rax
       mov      rax, qword ptr [rbp]
       push     rax
       sub      rsp, 560
       mov      qword ptr [rsp+0x518], r15
       mov      qword ptr [rsp+0x510], r14
       mov      qword ptr [rsp+0x508], r13
       mov      qword ptr [rsp+0x500], r12
       mov      qword ptr [rsp+0x4F8], rdi
       mov      qword ptr [rsp+0x4F0], rsi
       mov      qword ptr [rsp+0x4E8], rbx
       lea      rbp, [rsp+0x230]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 ymmword ptr [rbp-0xE0], ymm4
       mov      rbx, gword ptr [rbp+0x300]

G_M000_IG02:                ;; offset=0x005F
       mov      rsi, gword ptr [rbp+0x2A0]
       mov      edi, dword ptr [rbp+0x2B0]
       mov      r14d, dword ptr [rbp+0x2B4]
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG106
       jmp      SHORT G_M000_IG04
       align    [2 bytes for IG03]

G_M000_IG03:                ;; offset=0x0080
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      eax, r14d
       mov      r15, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       mov      byte  ptr [r15+0x59], 0

G_M000_IG04:                ;; offset=0x009E
       cmp      r14d, dword ptr [rsi+0x10]
       jb       SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x00A4
       xor      esi, esi
       jmp      G_M000_IG14
       align    [0 bytes for IG06]

G_M000_IG06:                ;; offset=0x00AB
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG170
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, r15d
       sub      r11d, eax
       jo       G_M000_IG199
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, edi
       sub      eax, r10d
       jo       G_M000_IG199
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      eax, r14d
       sub      eax, r9d
       jo       G_M000_IG199
       cdq
       idiv     edx:eax, ecx
       imul     ecx, eax, 4
       jo       G_M000_IG199
       add      ecx, r10d
       jo       G_M000_IG199
       imul     ecx, ecx, 4
       jo       G_M000_IG199
       add      ecx, r11d
       jo       G_M000_IG199

G_M000_IG07:                ;; offset=0x0134
       cmp      ecx, dword ptr [r8+0x08]
       jae      G_M000_IG198
       mov      ecx, ecx
       mov      rcx, gword ptr [r8+8*rcx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG06

G_M000_IG08:                ;; offset=0x0150
       mov      rdx, rcx

G_M000_IG09:                ;; offset=0x0153
       test     rdx, rdx
       je       SHORT G_M000_IG12
       cmp      byte  ptr [rdx+0x55], 0
       jne      SHORT G_M000_IG12

G_M000_IG10:                ;; offset=0x015E
       cmp      dword ptr [rdx+0x50], 1
       jg       G_M000_IG57

G_M000_IG11:                ;; offset=0x0168
       mov      byte  ptr [rdx+0x59], 1

G_M000_IG12:                ;; offset=0x016C
       cmp      dword ptr [rbx+0x27C], 3
       je       G_M000_IG69

G_M000_IG13:                ;; offset=0x0179
       mov      rsi, qword ptr [rbp-0x148]
       inc      esi

G_M000_IG14:                ;; offset=0x0182
       mov      rcx, gword ptr [rbx+0x88]
       cmp      esi, dword ptr [rcx+0x30]
       jge      G_M000_IG87

G_M000_IG15:                ;; offset=0x0192
       mov      rdi, gword ptr [rbx+0x88]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       je       G_M000_IG26

G_M000_IG16:                ;; offset=0x01A6
       mov      rdx, gword ptr [rax+0x08]
       cmp      byte  ptr [rdx], dl
       cmp      esi, dword ptr [rdx+0x30]
       jge      G_M000_IG181
       mov      rdx, gword ptr [rdx+0x10]
       cmp      esi, dword ptr [rdx+0x08]
       jae      G_M000_IG198
       mov      qword ptr [rbp-0x148], rsi
       lea      rcx, [rsi+2*rsi]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       vmovsd   xmm0, qword ptr [rdx]
       mov      r15d, dword ptr [rdx+0x08]
       mov      edi, dword ptr [rdx+0x0C]
       mov      r14d, dword ptr [rdx+0x10]
       mov      dword ptr [rbp-0x114], r15d
       mov      dword ptr [rbp-0x118], edi
       mov      dword ptr [rbp-0x11C], r14d
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG17
       je       G_M000_IG13

G_M000_IG17:                ;; offset=0x0205
       mov      r13d, r15d
       mov      r12d, edi
       mov      eax, r14d
       and      r13d, -16
       and      r12d, -16
       and      eax, -16
       mov      dword ptr [rbp-0xE4], eax
       xor      edx, edx
       sub      edx, dword ptr [rbx+0x274]
       jo       G_M000_IG199
       cmp      r13d, edx
       jl       G_M000_IG21
       cmp      r13d, dword ptr [rbx+0x274]
       jge      G_M000_IG21
       cmp      r12d, 31
       ja       G_M000_IG21
       cmp      eax, -16
       jl       G_M000_IG21
       cmp      eax, 16
       jge      G_M000_IG21
       mov      r8, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x160], r8
       cmp      gword ptr [r8+0x08], 0
       je       G_M000_IG29

G_M000_IG18:                ;; offset=0x0275
       mov      r10, gword ptr [r8+0x18]
       mov      gword ptr [rbp-0x170], r10
       test     r10, r10
       jne      G_M000_IG138
       imul     edx, r13d, 0xFFFFFFFFA5555529
       add      edx, r12d
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      edx, eax
       mov      rcx, gword ptr [r8+0x08]
       mov      r10d, edx
       imul     r10, qword ptr [r8+0x30]
       shr      r10, 32
       inc      r10
       mov      r11d, dword ptr [rcx+0x08]
       imul     r11, r10
       shr      r11, 32
       cmp      r11d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      r11d, r11d
       lea      rcx, bword ptr [rcx+4*r11+0x10]
       mov      ecx, dword ptr [rcx]
       mov      r11, gword ptr [r8+0x10]
       xor      r8d, r8d
       mov      dword ptr [rbp-0x64], r8d
       dec      ecx
       cmp      dword ptr [r11+0x08], ecx
       jbe      G_M000_IG29
       align    [0 bytes for IG19]

G_M000_IG19:                ;; offset=0x02E5
       mov      ecx, ecx
       shl      rcx, 5
       lea      r10, bword ptr [r11+rcx+0x10]
       cmp      dword ptr [r10+0x08], edx
       jne      G_M000_IG27

G_M000_IG20:                ;; offset=0x02FA
       mov      ecx, dword ptr [r10+0x10]
       mov      r9d, dword ptr [r10+0x14]
       mov      r8d, dword ptr [r10+0x18]
       cmp      ecx, r13d
       jne      G_M000_IG27
       cmp      r9d, r12d
       jne      G_M000_IG27
       cmp      r8d, eax
       jne      G_M000_IG27

G_M000_IG21:                ;; offset=0x0321
       mov      r13, gword ptr [rbx+0x08]
       mov      r12d, r15d
       and      r12d, -16
       mov      eax, edi
       and      eax, -16
       mov      r8d, r14d
       and      r8d, -16
       mov      dword ptr [rbp-0xEC], eax
       mov      dword ptr [rbp-0xF0], r8d
       cmp      gword ptr [r13+0x08], 0
       je       G_M000_IG56

G_M000_IG22:                ;; offset=0x0350
       mov      r10, gword ptr [r13+0x18]
       mov      gword ptr [rbp-0x1C0], r10
       test     r10, r10
       jne      G_M000_IG166
       imul     edx, r12d, 0xFFFFFFFFA5555529
       add      edx, eax
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      edx, r8d
       mov      rcx, gword ptr [r13+0x08]
       mov      r10d, edx
       imul     r10, qword ptr [r13+0x30]
       shr      r10, 32
       inc      r10
       mov      r11d, dword ptr [rcx+0x08]
       imul     r11, r10
       shr      r11, 32
       cmp      r11d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      r11d, r11d
       lea      rcx, bword ptr [rcx+4*r11+0x10]
       mov      ecx, dword ptr [rcx]
       mov      r11, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0xA8], r10d
       dec      ecx
       cmp      dword ptr [r11+0x08], ecx
       jbe      G_M000_IG56
       align    [0 bytes for IG23]

G_M000_IG23:                ;; offset=0x03C3
       mov      ecx, ecx
       shl      rcx, 5
       lea      r13, bword ptr [r11+rcx+0x10]
       cmp      dword ptr [r13+0x08], edx
       jne      G_M000_IG54

G_M000_IG24:                ;; offset=0x03D8
       mov      ecx, dword ptr [r13+0x10]
       mov      r9d, dword ptr [r13+0x14]
       mov      r10d, dword ptr [r13+0x18]
       cmp      ecx, r12d
       jne      G_M000_IG54
       cmp      r9d, eax
       jne      G_M000_IG54
       cmp      r10d, r8d
       jne      G_M000_IG54

G_M000_IG25:                ;; offset=0x03FF
       mov      rcx, gword ptr [r13]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG08
       jmp      G_M000_IG06

G_M000_IG26:                ;; offset=0x0413
       mov      rcx, 0x7FF9E8D22D80
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, r14
       jmp      G_M000_IG16
       align    [0 bytes for IG48]

G_M000_IG27:                ;; offset=0x0445
       mov      ecx, dword ptr [r10+0x0C]
       mov      r8d, dword ptr [rbp-0x64]
       inc      r8d
       cmp      dword ptr [r11+0x08], r8d
       jb       G_M000_IG184

G_M000_IG28:                ;; offset=0x045A
       cmp      dword ptr [r11+0x08], ecx
       mov      dword ptr [rbp-0x64], r8d
       ja       G_M000_IG19

G_M000_IG29:                ;; offset=0x0468
       cmp      dword ptr [rbx+0x244], 0x40000
       jge      G_M000_IG182
       mov      rdx, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x150], rdx
       mov      rcx, 0x7FF9E8D00A40
       call     CORINFO_HELP_NEWSFAST
       mov      gword ptr [rbp-0x158], rax
       vmovsd   xmm0, qword ptr [rbx+0x1B0]
       mov      dword ptr [rax+0x5C], r13d
       mov      dword ptr [rax+0x60], r12d
       mov      edx, dword ptr [rbp-0xE4]
       mov      dword ptr [rax+0x64], edx
       mov      dword ptr [rax+0x50], 16
       mov      rcx, 0x4030000000000000
       mov      qword ptr [rax+0x10], rcx
       mov      rcx, 0x4050000000000000
       mov      qword ptr [rax+0x18], rcx
       mov      byte  ptr [rax+0x54], 0
       vmovsd   qword ptr [rax+0x20], xmm0
       mov      dword ptr [rbp-0xE8], edx
       mov      r8, gword ptr [rbp-0x150]
       cmp      gword ptr [r8+0x08], 0
       mov      rax, gword ptr [rbp-0x158]
       je       G_M000_IG35

G_M000_IG30:                ;; offset=0x04FC
       mov      r8, gword ptr [rbp-0x150]
       mov      r10, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x180], r10
       mov      r9, gword ptr [r8+0x18]
       mov      gword ptr [rbp-0x188], r9
       test     r9, r9
       jne      G_M000_IG148
       imul     ecx, r13d, 0xFFFFFFFFA5555529
       add      ecx, r12d
       imul     r11d, ecx, 0xFFFFFFFFA5555529
       mov      edx, dword ptr [rbp-0xE8]
       add      r11d, edx

G_M000_IG31:                ;; offset=0x053C
       mov      dword ptr [rbp-0x68], r11d
       xor      ecx, ecx
       mov      dword ptr [rbp-0x6C], ecx
       mov      r8, gword ptr [rbp-0x150]
       mov      rdx, gword ptr [r8+0x08]
       mov      r9d, r11d
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      ecx, dword ptr [rdx+0x08]
       imul     rcx, r9
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG198
       mov      ecx, ecx
       lea      r9, bword ptr [rdx+4*rcx+0x10]
       mov      bword ptr [rbp-0x190], r9
       mov      ecx, dword ptr [r9]
       dec      ecx
       cmp      gword ptr [rbp-0x188], 0
       jne      G_M000_IG152
       mov      r10, gword ptr [rbp-0x180]
       cmp      dword ptr [r10+0x08], ecx
       ja       G_M000_IG40

G_M000_IG32:                ;; offset=0x05A5
       mov      r8, gword ptr [rbp-0x150]
       cmp      dword ptr [r8+0x40], 0
       jg       G_M000_IG153
       mov      edx, dword ptr [r8+0x38]
       mov      dword ptr [rbp-0x74], edx
       cmp      dword ptr [r10+0x08], edx
       je       G_M000_IG42

G_M000_IG33:                ;; offset=0x05C8
       mov      edx, dword ptr [rbp-0x74]
       mov      r10d, edx
       lea      ecx, [r10+0x01]
       mov      dword ptr [r8+0x38], ecx
       mov      rcx, gword ptr [r8+0x10]

G_M000_IG34:                ;; offset=0x05DA
       cmp      r10d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      dword ptr [rbp-0x78], r10d
       mov      edx, r10d
       shl      rdx, 5
       lea      rcx, bword ptr [rcx+rdx+0x10]
       mov      dword ptr [rcx+0x08], r11d
       mov      r9, bword ptr [rbp-0x190]
       mov      edx, dword ptr [r9]
       dec      edx
       mov      dword ptr [rcx+0x0C], edx
       mov      dword ptr [rcx+0x10], r13d
       mov      dword ptr [rcx+0x14], r12d
       mov      r12d, dword ptr [rbp-0xE8]
       mov      dword ptr [rcx+0x18], r12d
       mov      rdx, rax
       call     CORINFO_HELP_ASSIGN_REF
       mov      r13d, dword ptr [rbp-0x78]
       inc      r13d
       mov      r12, bword ptr [rbp-0x190]
       mov      dword ptr [r12], r13d
       mov      r13, gword ptr [rbp-0x150]
       inc      dword ptr [r13+0x44]
       mov      byte  ptr [rbx+0x290], 1
       mov      edx, dword ptr [rbx+0x244]
       add      edx, 1
       jo       G_M000_IG199
       mov      dword ptr [rbx+0x244], edx
       jmp      G_M000_IG21

G_M000_IG35:                ;; offset=0x0660
       mov      rcx, 0x7FFA22DD4D30
       xor      r10d, r10d
       mov      r9d, 72

G_M000_IG36:                ;; offset=0x0673
       mov      r11d, dword ptr [rcx+r10]
       test     r11d, r11d
       jge      SHORT G_M000_IG38

G_M000_IG37:                ;; offset=0x067C
       add      r10, 4
       dec      r9d
       jne      SHORT G_M000_IG36
       jmp      G_M000_IG142

G_M000_IG38:                ;; offset=0x068A
       mov      r10d, r11d

G_M000_IG39:                ;; offset=0x068D
       mov      dword ptr [rbp-0x7C], r10d
       movsxd   rdx, r10d
       mov      rcx, 0x7FF9E88DCC48
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x198], rax
       mov      edx, dword ptr [rbp-0x7C]
       mov      rcx, 0x7FF9E8D0C2D8
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x1A0], rax
       mov      r10, gword ptr [rbp-0x150]
       mov      dword ptr [r10+0x3C], -1
       mov      rax, -1
       mov      ecx, dword ptr [rbp-0x7C]
       xor      edx, edx
       div      rdx:rax, rcx
       inc      rax
       mov      qword ptr [r10+0x30], rax
       lea      rcx, bword ptr [r10+0x08]
       mov      rdx, gword ptr [rbp-0x198]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x150]
       lea      rcx, bword ptr [rax+0x10]
       mov      rdx, gword ptr [rbp-0x1A0]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x158]
       jmp      G_M000_IG30

G_M000_IG40:                ;; offset=0x071E
       mov      edx, ecx
       shl      rdx, 5
       mov      gword ptr [rbp-0x180], r10
       lea      rcx, bword ptr [r10+rdx+0x10]
       mov      bword ptr [rbp-0x1F0], rcx
       cmp      dword ptr [rcx+0x08], r11d
       je       G_M000_IG149

G_M000_IG41:                ;; offset=0x0741
       mov      ecx, dword ptr [rcx+0x0C]
       mov      edx, dword ptr [rbp-0x6C]
       inc      edx
       mov      r10, gword ptr [rbp-0x180]
       cmp      dword ptr [r10+0x08], edx
       jb       G_M000_IG184
       cmp      dword ptr [r10+0x08], ecx
       mov      dword ptr [rbp-0x6C], edx
       mov      r11d, dword ptr [rbp-0x68]
       ja       SHORT G_M000_IG40
       jmp      G_M000_IG32

G_M000_IG42:                ;; offset=0x076C
       mov      ecx, dword ptr [r8+0x38]
       lea      r10d, [rcx+rcx]
       cmp      r10d, 0x7FFFFFC3
       ja       G_M000_IG154

G_M000_IG43:                ;; offset=0x0781
       mov      ecx, r10d
       call     [System.Collections.HashHelpers:GetPrime(int):int]

G_M000_IG44:                ;; offset=0x078A
       mov      dword ptr [rbp-0x94], eax
       movsxd   rdx, eax
       mov      rcx, 0x7FF9E8D0C2D8
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x1A8], rax
       mov      r10, gword ptr [rbp-0x150]
       mov      r9d, dword ptr [r10+0x38]
       mov      dword ptr [rbp-0x98], r9d
       mov      rcx, gword ptr [r10+0x10]
       mov      rdx, rcx
       mov      gword ptr [rbp-0x1B0], rdx
       test     rdx, rdx
       je       G_M000_IG163
       mov      rcx, qword ptr [rdx]
       cmp      rcx, qword ptr [rax]
       jne      G_M000_IG160
       cmp      dword ptr [rcx+0x04], 24
       jne      G_M000_IG159
       cmp      r9d, dword ptr [rdx+0x08]
       ja       G_M000_IG158
       cmp      r9d, dword ptr [rax+0x08]
       ja       G_M000_IG157
       mov      r8d, r9d
       movzx    r11, word  ptr [rcx]
       imul     r8, r11
       add      rdx, 16
       lea      r11, bword ptr [rax+0x10]
       test     dword ptr [rcx], 0x1000000
       je       G_M000_IG162
       mov      rax, gword ptr [rbp-0x1A8]
       cmp      r8, 0x4000
       ja       G_M000_IG161

G_M000_IG45:                ;; offset=0x082F
       mov      rcx, r11
       call     System.Buffer:BulkMoveWithWriteBarrierInternal(byref,byref,nuint)
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG156

G_M000_IG46:                ;; offset=0x0844
       mov      edx, dword ptr [rbp-0x94]
       mov      rcx, 0x7FF9E88DCC48
       call     CORINFO_HELP_NEWARR_1_VC
       mov      rdx, rax
       mov      rax, gword ptr [rbp-0x150]
       lea      rcx, bword ptr [rax+0x08]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, -1
       mov      ecx, dword ptr [rbp-0x94]
       xor      edx, edx
       div      rdx:rax, rcx
       inc      rax
       mov      r8, gword ptr [rbp-0x150]
       mov      qword ptr [r8+0x30], rax
       xor      ecx, ecx
       mov      edx, dword ptr [rbp-0x98]
       test     edx, edx
       jle      G_M000_IG53

G_M000_IG47:                ;; offset=0x089F
       mov      rax, gword ptr [rbp-0x1A8]
       cmp      dword ptr [rax+0x08], edx
       jl       G_M000_IG51

G_M000_IG48:                ;; offset=0x08AF
       mov      r10d, ecx
       shl      r10, 5
       cmp      dword ptr [rax+r10+0x1C], -1
       jl       SHORT G_M000_IG49
       mov      r9d, dword ptr [rax+r10+0x18]
       mov      r11, gword ptr [r8+0x08]
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      edx, dword ptr [r11+0x08]
       imul     rdx, r9
       shr      rdx, 32
       cmp      edx, dword ptr [r11+0x08]
       jae      G_M000_IG198
       mov      edx, edx
       lea      rdx, bword ptr [r11+4*rdx+0x10]
       mov      r11d, dword ptr [rdx]
       dec      r11d
       mov      dword ptr [rax+r10+0x1C], r11d
       lea      r10d, [rcx+0x01]
       mov      dword ptr [rdx], r10d

G_M000_IG49:                ;; offset=0x0902
       inc      ecx
       mov      r10d, dword ptr [rbp-0x98]
       cmp      ecx, r10d
       jl       SHORT G_M000_IG48

G_M000_IG50:                ;; offset=0x0910
       lea      rcx, bword ptr [r8+0x10]
       mov      rdx, rax
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x150]
       mov      rcx, gword ptr [rax+0x08]
       mov      edx, dword ptr [rbp-0x68]
       mov      r8d, edx
       imul     r8, qword ptr [rax+0x30]
       shr      r8, 32
       inc      r8
       mov      r10d, dword ptr [rcx+0x08]
       imul     r8, r10
       shr      r8, 32
       cmp      r8d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      r8d, r8d
       lea      r9, bword ptr [rcx+4*r8+0x10]
       mov      r8, r9
       mov      bword ptr [rbp-0x190], r8
       mov      r8, rax
       mov      r11d, edx
       mov      rax, gword ptr [rbp-0x158]
       jmp      G_M000_IG33

G_M000_IG51:                ;; offset=0x0973
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG198
       mov      r10d, ecx
       shl      r10, 5
       lea      r10, bword ptr [rax+r10+0x10]
       mov      bword ptr [rbp-0x1F8], r10
       cmp      dword ptr [r10+0x0C], -1
       jl       SHORT G_M000_IG52
       mov      r9d, dword ptr [r10+0x08]
       mov      r11, gword ptr [r8+0x08]
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      r10d, dword ptr [r11+0x08]
       imul     r10, r9
       shr      r10, 32
       cmp      r10d, dword ptr [r11+0x08]
       jae      G_M000_IG198
       mov      r10d, r10d
       lea      r10, bword ptr [r11+4*r10+0x10]
       mov      r9d, dword ptr [r10]
       dec      r9d
       mov      r11, bword ptr [rbp-0x1F8]
       mov      dword ptr [r11+0x0C], r9d
       lea      r9d, [rcx+0x01]
       mov      dword ptr [r10], r9d

G_M000_IG52:                ;; offset=0x09E0
       inc      ecx
       mov      edx, dword ptr [rbp-0x98]
       cmp      ecx, edx
       jl       SHORT G_M000_IG51
       jmp      G_M000_IG50

G_M000_IG53:                ;; offset=0x09F1
       mov      rax, gword ptr [rbp-0x1A8]
       jmp      G_M000_IG50
       align    [0 bytes for IG59]

G_M000_IG54:                ;; offset=0x09FD
       mov      ecx, dword ptr [r13+0x0C]
       mov      r10d, dword ptr [rbp-0xA8]
       inc      r10d
       cmp      dword ptr [r11+0x08], r10d
       jb       G_M000_IG184

G_M000_IG55:                ;; offset=0x0A15
       cmp      dword ptr [r11+0x08], ecx
       mov      dword ptr [rbp-0xA8], r10d
       ja       G_M000_IG23

G_M000_IG56:                ;; offset=0x0A26
       xor      rdx, rdx
       jmp      G_M000_IG09

G_M000_IG57:                ;; offset=0x0A2D
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      r13, gword ptr [rbx+0x08]
       mov      r12d, r15d
       and      r12d, -16
       mov      eax, edi
       and      eax, -16
       mov      r8d, r14d
       and      r8d, -16
       mov      dword ptr [rbp-0xF4], eax
       mov      dword ptr [rbp-0xF8], r8d
       cmp      gword ptr [r13+0x08], 0
       je       G_M000_IG68

G_M000_IG58:                ;; offset=0x0A65
       mov      r10, gword ptr [r13+0x18]
       mov      gword ptr [rbp-0x1D0], r10
       test     r10, r10
       jne      G_M000_IG171
       imul     edx, r12d, 0xFFFFFFFFA5555529
       add      edx, eax
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      edx, r8d
       mov      rcx, gword ptr [r13+0x08]
       mov      r10d, edx
       imul     r10, qword ptr [r13+0x30]
       shr      r10, 32
       inc      r10
       mov      r11d, dword ptr [rcx+0x08]
       imul     r11, r10
       shr      r11, 32
       cmp      r11d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      r11d, r11d
       lea      rcx, bword ptr [rcx+4*r11+0x10]
       mov      ecx, dword ptr [rcx]
       mov      r11, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0xB4], r10d
       dec      ecx
       cmp      dword ptr [r11+0x08], ecx
       jbe      G_M000_IG68

G_M000_IG59:                ;; offset=0x0AD8
       mov      ecx, ecx
       shl      rcx, 5
       lea      r13, bword ptr [r11+rcx+0x10]
       cmp      dword ptr [r13+0x08], edx
       jne      G_M000_IG66

G_M000_IG60:                ;; offset=0x0AED
       mov      ecx, dword ptr [r13+0x10]
       mov      r9d, dword ptr [r13+0x14]
       mov      r10d, dword ptr [r13+0x18]
       cmp      ecx, r12d
       jne      G_M000_IG66
       cmp      r9d, eax
       jne      G_M000_IG66
       cmp      r10d, r8d
       jne      G_M000_IG66

G_M000_IG61:                ;; offset=0x0B14
       mov      rcx, gword ptr [r13]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG64
       align    [0 bytes for IG62]

G_M000_IG62:                ;; offset=0x0B23
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG175
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, r15d
       sub      r11d, eax
       jo       G_M000_IG199
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, edi
       sub      eax, r10d
       jo       G_M000_IG199
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      eax, r14d
       sub      eax, r9d
       jo       G_M000_IG199
       cdq
       idiv     edx:eax, ecx
       imul     edx, eax, 4
       jo       G_M000_IG199
       add      edx, r10d
       jo       G_M000_IG199
       imul     edx, edx, 4
       jo       G_M000_IG199
       add      edx, r11d
       jo       G_M000_IG199

G_M000_IG63:                ;; offset=0x0BAC
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG198
       mov      edx, edx
       mov      rcx, gword ptr [r8+8*rdx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG62

G_M000_IG64:                ;; offset=0x0BC8
       mov      rdx, rcx

G_M000_IG65:                ;; offset=0x0BCB
       jmp      G_M000_IG10

G_M000_IG66:                ;; offset=0x0BD0
       mov      ecx, dword ptr [r13+0x0C]
       mov      r10d, dword ptr [rbp-0xB4]
       inc      r10d
       cmp      dword ptr [r11+0x08], r10d
       jb       G_M000_IG184

G_M000_IG67:                ;; offset=0x0BE8
       cmp      dword ptr [r11+0x08], ecx
       mov      dword ptr [rbp-0xB4], r10d
       ja       G_M000_IG59

G_M000_IG68:                ;; offset=0x0BF9
       xor      rdx, rdx
       jmp      SHORT G_M000_IG65
       align    [0 bytes for IG72]

G_M000_IG69:                ;; offset=0x0BFD
       mov      r13d, -4
       jmp      SHORT G_M000_IG71

G_M000_IG70:                ;; offset=0x0C05
       add      r13d, 4
       cmp      r13d, 4
       jg       G_M000_IG13

G_M000_IG71:                ;; offset=0x0C13
       mov      r12d, -4
       mov      edx, r15d
       add      edx, r13d
       jo       G_M000_IG199
       jmp      G_M000_IG85

G_M000_IG72:                ;; offset=0x0C2A
       mov      r9, gword ptr [r8+0x08]
       mov      rdx, gword ptr [r8+0x08]
       cmp      dword ptr [rdx+0x08], 4
       je       G_M000_IG180
       mov      edx, dword ptr [r8+0x5C]
       mov      r11d, dword ptr [r8+0x60]
       mov      esi, dword ptr [r8+0x64]
       mov      r8d, dword ptr [r8+0x50]
       mov      r13d, r8d
       sar      r13d, 31
       and      r13d, 3
       add      r8d, r13d
       sar      r8d, 2
       mov      eax, dword ptr [rbp-0xFC]
       mov      r13d, eax
       sub      r13d, edx
       jo       G_M000_IG199
       mov      eax, r13d
       cdq
       idiv     edx:eax, r8d
       mov      r13d, eax
       mov      r10d, dword ptr [rbp-0x100]
       mov      eax, r10d
       sub      eax, r11d
       jo       G_M000_IG199
       cdq
       idiv     edx:eax, r8d
       mov      r11d, eax
       mov      ecx, dword ptr [rbp-0x104]
       mov      eax, ecx
       sub      eax, esi
       jo       G_M000_IG199
       cdq
       idiv     edx:eax, r8d
       imul     edx, eax, 4
       jo       G_M000_IG199
       add      edx, r11d
       jo       G_M000_IG199
       imul     edx, edx, 4
       jo       G_M000_IG199
       add      edx, r13d
       jo       G_M000_IG199

G_M000_IG73:                ;; offset=0x0CCC
       cmp      edx, dword ptr [r9+0x08]
       jae      G_M000_IG198
       mov      edx, edx
       mov      r8, gword ptr [r9+8*rdx+0x10]
       cmp      gword ptr [r8+0x08], 0
       jne      G_M000_IG72

G_M000_IG74:                ;; offset=0x0CE8
       mov      rdx, r8

G_M000_IG75:                ;; offset=0x0CEB
       test     rdx, rdx
       je       SHORT G_M000_IG77
       cmp      byte  ptr [rdx+0x55], 0
       jne      SHORT G_M000_IG77
       cmp      dword ptr [rdx+0x50], 1
       jg       G_M000_IG86

G_M000_IG76:                ;; offset=0x0D00
       mov      byte  ptr [rdx+0x59], 1

G_M000_IG77:                ;; offset=0x0D04
       mov      esi, dword ptr [rbp+0x27C]
       add      esi, 4
       cmp      esi, 4
       mov      eax, esi
       mov      edi, dword ptr [rbp-0x118]
       mov      r13d, dword ptr [rbp+0x284]
       mov      r14d, dword ptr [rbp-0x11C]
       mov      r15d, dword ptr [rbp-0x114]
       jg       G_M000_IG84

G_M000_IG78:                ;; offset=0x0D33
       mov      dword ptr [rbp+0x284], r13d
       mov      r8d, r15d
       add      r8d, r13d
       jo       G_M000_IG199
       mov      r10d, edi
       add      r10d, r12d
       jo       G_M000_IG199
       mov      dword ptr [rbp+0x27C], eax
       mov      r9d, r14d
       add      r9d, eax
       jo       G_M000_IG199
       mov      dword ptr [rbp-0xFC], r8d
       mov      dword ptr [rbp-0x100], r10d
       mov      dword ptr [rbp-0x104], r9d
       mov      edx, r8d
       and      edx, -16
       mov      ecx, r10d
       and      ecx, -16
       mov      r11d, r9d
       and      r11d, -16
       mov      dword ptr [rbp-0x130], edx
       mov      dword ptr [rbp-0x12C], ecx
       mov      dword ptr [rbp-0x128], r11d
       lea      rdx, [rbp-0x130]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      eax, dword ptr [rbp-0xFC]
       mov      r8d, eax
       mov      r10d, dword ptr [rbp-0x100]
       mov      r9d, r10d
       mov      r11, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x1D8], r11
       and      r8d, -16
       and      r9d, -16
       mov      ecx, dword ptr [rbp-0x104]
       mov      edx, ecx
       and      edx, -16
       mov      dword ptr [rbp-0x108], r8d
       mov      dword ptr [rbp-0x10C], r9d
       mov      dword ptr [rbp-0x110], edx
       mov      rsi, gword ptr [r11+0x08]
       test     rsi, rsi
       je       G_M000_IG130

G_M000_IG79:                ;; offset=0x0E01
       mov      r13, gword ptr [r11+0x18]
       test     r13, r13
       jne      G_M000_IG176
       imul     r13d, r8d, 0xFFFFFFFFA5555529
       add      r13d, r9d
       imul     r13d, r13d, 0xFFFFFFFFA5555529
       add      r13d, edx
       mov      r14d, r13d
       imul     r14, qword ptr [r11+0x30]
       shr      r14, 32
       inc      r14
       mov      edi, dword ptr [rsi+0x08]
       mov      r15d, edi
       imul     r14, r15
       shr      r14, 32
       cmp      r14d, edi
       jae      G_M000_IG198
       mov      edi, r14d
       lea      rsi, bword ptr [rsi+4*rdi+0x10]
       mov      esi, dword ptr [rsi]
       mov      r11, gword ptr [r11+0x10]
       xor      edi, edi
       mov      dword ptr [rbp-0xBC], edi
       dec      esi
       cmp      dword ptr [r11+0x08], esi
       jbe      G_M000_IG130
       align    [0 bytes for IG80]

G_M000_IG80:                ;; offset=0x0E6A
       mov      esi, esi
       shl      rsi, 5
       lea      rsi, bword ptr [r11+rsi+0x10]
       cmp      dword ptr [rsi+0x08], r13d
       jne      G_M000_IG129

G_M000_IG81:                ;; offset=0x0E7F
       mov      r14d, dword ptr [rsi+0x10]
       mov      r15d, dword ptr [rsi+0x14]
       mov      edi, dword ptr [rsi+0x18]
       cmp      r14d, r8d
       jne      G_M000_IG129
       cmp      r15d, r9d
       jne      G_M000_IG129
       cmp      edi, edx
       jne      G_M000_IG129

G_M000_IG82:                ;; offset=0x0EA4
       mov      r8, gword ptr [rsi]
       cmp      gword ptr [r8+0x08], 0
       jne      G_M000_IG72

G_M000_IG83:                ;; offset=0x0EB2
       mov      r10d, dword ptr [rbp-0x100]
       jmp      G_M000_IG74

G_M000_IG84:                ;; offset=0x0EBE
       add      r12d, 4
       cmp      r12d, 4
       jg       G_M000_IG70

G_M000_IG85:                ;; offset=0x0ECC
       mov      eax, -4
       mov      edx, r15d
       add      edx, r13d
       jo       G_M000_IG199
       mov      edx, edi
       add      edx, r12d
       jo       G_M000_IG199
       jmp      G_M000_IG78
       align    [3 bytes for IG91]

G_M000_IG86:                ;; offset=0x0EF0
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      esi, dword ptr [rbp-0xFC]
       mov      dword ptr [rbp-0x130], esi
       mov      eax, dword ptr [rbp-0x100]
       mov      dword ptr [rbp-0x12C], eax
       mov      r8d, dword ptr [rbp-0x104]
       mov      dword ptr [rbp-0x128], r8d
       lea      rdx, [rbp-0x130]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       mov      rdx, rax
       cmp      dword ptr [rdx+0x50], 1
       jg       SHORT G_M000_IG86
       jmp      G_M000_IG76

G_M000_IG87:                ;; offset=0x0F3D
       cmp      dword ptr [rbx+0x274], 16
       jg       G_M000_IG131

G_M000_IG88:                ;; offset=0x0F4A
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r15d, r15d

G_M000_IG89:                ;; offset=0x0F56
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG185
       xor      r13d, r13d

G_M000_IG90:                ;; offset=0x0F6F
       mov      rsi, gword ptr [rbx+0x10]
       mov      r8d, dword ptr [rsi+0x14]
       xor      r14d, r14d
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG94

G_M000_IG91:                ;; offset=0x0F80
       mov      r8, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [r8+0x08]
       jae      G_M000_IG198
       mov      edx, r14d
       mov      r8, gword ptr [r8+8*rdx+0x10]
       mov      r12, r8
       inc      r14d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      r8d, r8d
       mov      qword ptr [r12+0x48], r8

G_M000_IG92:                ;; offset=0x0FB9
       mov      qword ptr [r12+0x40], r8

G_M000_IG93:                ;; offset=0x0FBE
       mov      qword ptr [r12+0x38], r8
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       cmp      r14d, dword ptr [rsi+0x10]
       jb       SHORT G_M000_IG91

G_M000_IG94:                ;; offset=0x0FD7
       xor      r8d, r8d
       mov      qword ptr [rbx+0x130], r8

G_M000_IG95:                ;; offset=0x0FE1
       mov      qword ptr [rbx+0x128], r8

G_M000_IG96:                ;; offset=0x0FE8
       mov      qword ptr [rbx+0x120], r8

G_M000_IG97:                ;; offset=0x0FEF
       mov      qword ptr [rbx+0x118], r8

G_M000_IG98:                ;; offset=0x0FF6
       mov      qword ptr [rbx+0x110], r8

G_M000_IG99:                ;; offset=0x0FFD
       mov      qword ptr [rbx+0x108], r8

G_M000_IG100:                ;; offset=0x1004
       mov      qword ptr [rbx+0x100], r8

G_M000_IG101:                ;; offset=0x100B
       mov      qword ptr [rbx+0xF8], r8
       mov      r8, qword ptr [rbx+0x1C8]
       mov      rdx, gword ptr [rbx+0x28]
       mov      edx, dword ptr [rdx+0x10]
       add      edx, dword ptr [rbx+0x254]
       jo       G_M000_IG199
       movsxd   rdx, edx
       add      r8, rdx
       jo       G_M000_IG199
       mov      qword ptr [rbx+0x1C8], r8
       xor      r8d, r8d
       mov      qword ptr [rbp+0x248], r8
       cmp      dword ptr [rbx+0x250], 1
       je       SHORT G_M000_IG107

G_M000_IG102:                ;; offset=0x1052
       mov      rsi, gword ptr [rbx+0x28]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG103:                ;; offset=0x105C
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG186
       mov      r8, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [r8+0x08]
       jae      G_M000_IG198
       lea      rdx, [r14+4*r14]

G_M000_IG104:                ;; offset=0x1078
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp+0x1F0], rcx

G_M000_IG105:                ;; offset=0x1093
       inc      r14d
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1D0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG103

G_M000_IG106:                ;; offset=0x10B2
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG107:                ;; offset=0x10B9
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      r12, rax
       mov      rcx, r12
       mov      edx, -2
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:.ctor(int):this]
       lea      rcx, bword ptr [r12+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp+0x220], rax

G_M000_IG108:                ;; offset=0x10F6
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E04E0
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG110

G_M000_IG109:                ;; offset=0x110E
       lea      rdx, [rbp+0x1F8]
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E04E8
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp+0x248]
       lea      rdx, [rbp+0x1F8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG108

G_M000_IG110:                ;; offset=0x1142
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E04F0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG111:                ;; offset=0x1156
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG187

G_M000_IG112:                ;; offset=0x1163
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG188
       xor      r13d, r13d

G_M000_IG113:                ;; offset=0x1173
       mov      rdx, gword ptr [rbx+0x20]
       inc      dword ptr [rdx+0x14]
       mov      ecx, dword ptr [rdx+0x10]
       xor      eax, eax
       mov      dword ptr [rdx+0x10], eax
       test     ecx, ecx
       jle      SHORT G_M000_IG115
       mov      rdx, gword ptr [rdx+0x08]
       test     rdx, rdx
       je       G_M000_IG189
       lea      rax, bword ptr [rdx+0x10]
       xor      r8d, r8d
       mov      r10, qword ptr [rdx]
       cmp      dword ptr [r10+0x04], 24
       jne      G_M000_IG190

G_M000_IG114:                ;; offset=0x11A8
       mov      r9d, r8d
       neg      r9d
       test     r8d, r8d
       jg       G_M000_IG191
       test     r9d, r9d
       jl       G_M000_IG191
       lea      r8d, [r9+rcx]
       cmp      r8d, dword ptr [rdx+0x08]
       ja       G_M000_IG191
       movzx    rdx, word  ptr [r10]
       mov      r8d, r9d
       imul     r8, rdx
       add      r8, rax
       mov      ecx, ecx
       imul     rdx, rcx
       test     dword ptr [r10], 0x1000000
       je       G_M000_IG192
       shr      rdx, 3
       mov      rcx, r8
       call     [System.SpanHelpers:ClearWithReferences(byref,nuint)]

G_M000_IG115:                ;; offset=0x11FC
       cmp      dword ptr [rbx+0x27C], 2
       jne      SHORT G_M000_IG123

G_M000_IG116:                ;; offset=0x1205
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG118

G_M000_IG117:                ;; offset=0x1211
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG106

G_M000_IG118:                ;; offset=0x121A
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG123

G_M000_IG119:                ;; offset=0x1220
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      eax, r14d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG117

G_M000_IG120:                ;; offset=0x1241
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG117

G_M000_IG121:                ;; offset=0x124E
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       jbe      G_M000_IG193

G_M000_IG122:                ;; offset=0x1265
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG117

G_M000_IG123:                ;; offset=0x127E
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG194

G_M000_IG124:                ;; offset=0x128B
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       jne      G_M000_IG195

G_M000_IG125:                ;; offset=0x1299
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp+0x248]
       jo       G_M000_IG199
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG126:                ;; offset=0x12B4
       vzeroupper
       add      rsp, 0x4E8
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG127:                ;; offset=0x12CB
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG197

G_M000_IG128:                ;; offset=0x12D5
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      edx, r14d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r14d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG127
       jmp      G_M000_IG106

G_M000_IG129:                ;; offset=0x1304
       mov      esi, dword ptr [rsi+0x0C]
       mov      edi, dword ptr [rbp-0xBC]
       inc      edi
       cmp      dword ptr [r11+0x08], edi
       jb       G_M000_IG184
       cmp      dword ptr [r11+0x08], esi
       mov      dword ptr [rbp-0xBC], edi
       ja       G_M000_IG80

G_M000_IG130:                ;; offset=0x1329
       xor      rdx, rdx
       mov      r10d, dword ptr [rbp-0x100]
       jmp      G_M000_IG75

G_M000_IG131:                ;; offset=0x1337
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      G_M000_IG135

G_M000_IG132:                ;; offset=0x134F
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp+0x258]
       xor      r8d, r8d
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x48]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x48]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       lea      rdx, [rbp+0x258]
       xor      r8d, r8d
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x58]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp+0x258]
       mov      r8d, 1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x48]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x48]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       lea      rdx, [rbp+0x258]
       mov      r8d, 1
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x58]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp+0x258]
       mov      r8d, 2
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x48]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x48]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]

G_M000_IG133:                ;; offset=0x148C
       lea      rdx, [rbp+0x258]
       mov      r8d, 2
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp+0x258]
       lea      rdx, [rbp-0x58]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0x58]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]

G_M000_IG134:                ;; offset=0x14C9
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG106

G_M000_IG135:                ;; offset=0x14D2
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG88

G_M000_IG136:                ;; offset=0x14DC
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG198
       mov      r9d, r14d
       mov      r15, gword ptr [rcx+8*r9+0x10]
       inc      r14d
       vmovsd   xmm0, qword ptr [r15+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG132
       jne      G_M000_IG132

G_M000_IG137:                ;; offset=0x150F
       cmp      byte  ptr [r15+0x59], 0
       je       SHORT G_M000_IG134
       jmp      G_M000_IG132

G_M000_IG138:                ;; offset=0x151B
       mov      dword ptr [rbp-0x130], r13d
       mov      dword ptr [rbp-0x12C], r12d
       mov      dword ptr [rbp-0x128], eax
       lea      rdx, [rbp-0x130]
       mov      rcx, r10
       mov      r11, 0x7FF9E87E04F8
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0x5C], eax
       mov      r8, gword ptr [rbp-0x160]
       mov      rdx, gword ptr [r8+0x08]
       mov      ecx, eax
       imul     rcx, qword ptr [r8+0x30]
       shr      rcx, 32
       inc      rcx
       mov      r11d, dword ptr [rdx+0x08]
       imul     rcx, r11
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG198
       mov      ecx, ecx
       lea      rdx, bword ptr [rdx+4*rcx+0x10]
       mov      edx, dword ptr [rdx]
       mov      r10, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x178], r10
       xor      r9d, r9d
       mov      dword ptr [rbp-0x60], r9d
       dec      edx

G_M000_IG139:                ;; offset=0x1594
       cmp      dword ptr [r10+0x08], edx
       jbe      G_M000_IG141
       mov      r8d, edx
       shl      r8, 5
       lea      r8, bword ptr [r10+r8+0x10]
       mov      r11, r8
       cmp      dword ptr [r11+0x08], eax
       jne      SHORT G_M000_IG140
       mov      bword ptr [rbp-0x168], r11
       mov      r8, qword ptr [r11+0x10]
       mov      qword ptr [rbp-0x130], r8
       mov      r8d, dword ptr [r11+0x18]
       mov      dword ptr [rbp-0x128], r8d
       mov      dword ptr [rbp-0x140], r13d
       mov      dword ptr [rbp-0x13C], r12d
       mov      ecx, dword ptr [rbp-0xE4]
       mov      dword ptr [rbp-0x138], ecx
       lea      r8, [rbp-0x140]
       lea      rdx, [rbp-0x130]
       mov      rcx, gword ptr [rbp-0x170]
       mov      r11, 0x7FF9E87E0500
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       mov      r11, bword ptr [rbp-0x168]
       jne      G_M000_IG21

G_M000_IG140:                ;; offset=0x161B
       mov      edx, dword ptr [r11+0x0C]
       mov      r9d, dword ptr [rbp-0x60]
       inc      r9d
       mov      r10, gword ptr [rbp-0x178]
       cmp      dword ptr [r10+0x08], r9d
       mov      dword ptr [rbp-0x60], r9d
       mov      eax, dword ptr [rbp-0x5C]
       jae      G_M000_IG139
       jmp      G_M000_IG184

G_M000_IG141:                ;; offset=0x1643
       mov      eax, dword ptr [rbp-0xE4]
       jmp      G_M000_IG29

G_M000_IG142:                ;; offset=0x164E
       mov      r10d, 1
       jmp      SHORT G_M000_IG145

G_M000_IG143:                ;; offset=0x1656
       mov      dword ptr [rbp-0x80], r10d
       mov      ecx, r10d
       call     [System.Collections.HashHelpers:IsPrime(int):bool]
       test     eax, eax
       je       SHORT G_M000_IG144
       mov      ecx, dword ptr [rbp-0x80]
       lea      r8d, [rcx-0x01]
       mov      edx, 0x288DF0CB
       mov      eax, edx
       imul     edx:eax, r8d
       mov      eax, edx
       shr      eax, 31
       sar      edx, 4
       add      edx, eax
       imul     edx, edx, 101
       sub      r8d, edx
       mov      dword ptr [rbp-0x80], ecx
       jne      SHORT G_M000_IG146

G_M000_IG144:                ;; offset=0x168D
       mov      ecx, dword ptr [rbp-0x80]
       add      ecx, 2
       mov      r10d, ecx
       mov      rax, gword ptr [rbp-0x158]

G_M000_IG145:                ;; offset=0x169D
       cmp      r10d, 0x7FFFFFFF
       jl       SHORT G_M000_IG143
       jmp      SHORT G_M000_IG147

G_M000_IG146:                ;; offset=0x16A8
       mov      ecx, dword ptr [rbp-0x80]
       mov      eax, ecx
       mov      r10d, eax
       jmp      G_M000_IG39

G_M000_IG147:                ;; offset=0x16B5
       xor      ecx, ecx
       xor      r10d, r10d
       jmp      G_M000_IG39

G_M000_IG148:                ;; offset=0x16BF
       mov      dword ptr [rbp-0x130], r13d
       mov      dword ptr [rbp-0x12C], r12d
       mov      edx, dword ptr [rbp-0xE8]
       mov      dword ptr [rbp-0x128], edx
       lea      rdx, [rbp-0x130]
       mov      rcx, r9
       mov      r11, 0x7FF9E87E0510
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      r11d, eax
       mov      rax, gword ptr [rbp-0x158]
       jmp      G_M000_IG31

G_M000_IG149:                ;; offset=0x16FF
       mov      rdx, qword ptr [rcx+0x10]
       mov      qword ptr [rbp-0x90], rdx
       mov      edx, dword ptr [rcx+0x18]
       mov      dword ptr [rbp-0x88], edx
       mov      dword ptr [rbp-0x130], r13d
       mov      dword ptr [rbp-0x12C], r12d
       mov      edx, dword ptr [rbp-0xE8]
       mov      dword ptr [rbp-0x128], edx
       lea      rdx, [rbp-0x130]
       lea      rcx, [rbp-0x90]
       call     [SpatialLab.Smoke.Site:Equals(SpatialLab.Smoke.Site):bool:this]
       test     eax, eax
       mov      rax, gword ptr [rbp-0x158]
       mov      rcx, bword ptr [rbp-0x1F0]
       je       G_M000_IG41
       jmp      G_M000_IG183

G_M000_IG150:                ;; offset=0x175C
       mov      edx, ecx
       shl      rdx, 5
       cmp      dword ptr [r10+rdx+0x18], r11d
       jne      G_M000_IG151
       mov      dword ptr [rbp-0x70], ecx
       mov      edx, ecx
       shl      rdx, 5
       mov      gword ptr [rbp-0x180], r10
       mov      r11, qword ptr [r10+rdx+0x20]
       mov      qword ptr [rbp-0x130], r11
       mov      r11d, dword ptr [r10+rdx+0x28]
       mov      dword ptr [rbp-0x128], r11d
       mov      dword ptr [rbp-0x140], r13d
       mov      dword ptr [rbp-0x13C], r12d
       mov      r11d, dword ptr [rbp-0xE8]
       mov      dword ptr [rbp-0x138], r11d
       lea      r8, [rbp-0x140]
       lea      rdx, [rbp-0x130]
       mov      rcx, gword ptr [rbp-0x188]
       mov      r11, 0x7FF9E87E0508
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       mov      rax, gword ptr [rbp-0x158]
       mov      ecx, dword ptr [rbp-0x70]
       mov      r10, gword ptr [rbp-0x180]
       jne      G_M000_IG183

G_M000_IG151:                ;; offset=0x17EC
       mov      ecx, ecx
       shl      rcx, 5
       mov      ecx, dword ptr [r10+rcx+0x1C]
       mov      edx, dword ptr [rbp-0x6C]
       inc      edx
       cmp      dword ptr [r10+0x08], edx
       mov      gword ptr [rbp-0x180], r10
       mov      dword ptr [rbp-0x6C], edx
       mov      r11d, dword ptr [rbp-0x68]
       jb       G_M000_IG184

G_M000_IG152:                ;; offset=0x1814
       mov      r10, gword ptr [rbp-0x180]
       cmp      dword ptr [r10+0x08], ecx
       ja       G_M000_IG150
       jmp      G_M000_IG32

G_M000_IG153:                ;; offset=0x182A
       mov      ecx, dword ptr [r8+0x3C]
       mov      edx, dword ptr [r8+0x3C]
       cmp      edx, dword ptr [r10+0x08]
       jae      G_M000_IG198
       shl      rdx, 5
       mov      edx, dword ptr [r10+rdx+0x1C]
       neg      edx
       add      edx, -3
       mov      dword ptr [r8+0x3C], edx
       dec      dword ptr [r8+0x40]
       mov      edx, ecx
       mov      rcx, r10
       mov      r10d, edx
       jmp      G_M000_IG34

G_M000_IG154:                ;; offset=0x185F
       cmp      ecx, 0x7FFFFFC3
       jge      SHORT G_M000_IG155
       mov      r9d, 0x7FFFFFC3
       mov      eax, r9d
       jmp      G_M000_IG44

G_M000_IG155:                ;; offset=0x1875
       jmp      G_M000_IG43

G_M000_IG156:                ;; offset=0x187A
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG46

G_M000_IG157:                ;; offset=0x1884
       jmp      SHORT G_M000_IG164

G_M000_IG158:                ;; offset=0x1886
       jmp      SHORT G_M000_IG164

G_M000_IG159:                ;; offset=0x1888
       jmp      SHORT G_M000_IG164

G_M000_IG160:                ;; offset=0x188A
       jmp      SHORT G_M000_IG164

G_M000_IG161:                ;; offset=0x188C
       mov      rcx, r11
       call     [System.Buffer:BulkMoveWithWriteBarrierBatch(byref,byref,nuint)]
       jmp      G_M000_IG46

G_M000_IG162:                ;; offset=0x189A
       mov      rcx, r11
       call     [System.SpanHelpers:Memmove(byref,byref,nuint)]
       jmp      G_M000_IG46

G_M000_IG163:                ;; offset=0x18A8
       xor      ecx, ecx
       mov      dword ptr [rbp-0x9C], ecx
       jmp      SHORT G_M000_IG165

G_M000_IG164:                ;; offset=0x18B2
       mov      rcx, rdx
       xor      edx, edx
       call     [System.Array:GetLowerBound(int):int:this]
       mov      dword ptr [rbp-0x9C], eax
       mov      rax, gword ptr [rbp-0x1A8]

G_M000_IG165:                ;; offset=0x18CA
       mov      rcx, rax
       xor      edx, edx
       call     [System.Array:GetLowerBound(int):int:this]
       mov      r9d, eax
       mov      eax, dword ptr [rbp-0x98]
       mov      dword ptr [rsp+0x20], eax
       xor      ecx, ecx
       mov      dword ptr [rsp+0x28], ecx
       mov      rcx, gword ptr [rbp-0x1B0]
       mov      edx, dword ptr [rbp-0x9C]
       mov      r8, gword ptr [rbp-0x1A8]
       call     [System.Array:CopyImpl(System.Array,int,System.Array,int,int,bool)]
       jmp      G_M000_IG46

G_M000_IG166:                ;; offset=0x1907
       mov      dword ptr [rbp-0x130], r12d
       mov      dword ptr [rbp-0x12C], eax
       mov      dword ptr [rbp-0x128], r8d
       lea      rdx, [rbp-0x130]
       mov      rcx, r10
       mov      r11, 0x7FF9E87E0518
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0xA0], eax
       mov      r8, gword ptr [r13+0x08]
       mov      edx, eax
       imul     rdx, qword ptr [r13+0x30]
       shr      rdx, 32
       inc      rdx
       mov      ecx, dword ptr [r8+0x08]
       imul     rdx, rcx
       shr      rdx, 32
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG198
       mov      edx, edx
       lea      r8, bword ptr [r8+4*rdx+0x10]
       mov      r8d, dword ptr [r8]
       mov      r13, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0xA4], r10d
       dec      r8d

G_M000_IG167:                ;; offset=0x197B
       cmp      dword ptr [r13+0x08], r8d
       jbe      G_M000_IG56
       mov      r8d, r8d
       shl      r8, 5
       lea      r8, bword ptr [r13+r8+0x10]
       mov      r9, r8
       cmp      dword ptr [r9+0x08], eax
       jne      SHORT G_M000_IG168
       mov      bword ptr [rbp-0x1B8], r9
       mov      r8, qword ptr [r9+0x10]
       mov      qword ptr [rbp-0x130], r8
       mov      r8d, dword ptr [r9+0x18]
       mov      dword ptr [rbp-0x128], r8d
       mov      dword ptr [rbp-0x140], r12d
       mov      r11d, dword ptr [rbp-0xEC]
       mov      dword ptr [rbp-0x13C], r11d
       mov      ecx, dword ptr [rbp-0xF0]
       mov      dword ptr [rbp-0x138], ecx
       lea      r8, [rbp-0x140]
       lea      rdx, [rbp-0x130]
       mov      rcx, gword ptr [rbp-0x1C0]
       mov      r11, 0x7FF9E87E0520
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       jne      SHORT G_M000_IG169
       mov      r9, bword ptr [rbp-0x1B8]

G_M000_IG168:                ;; offset=0x1A05
       mov      r8d, dword ptr [r9+0x0C]
       mov      r10d, dword ptr [rbp-0xA4]
       inc      r10d
       cmp      dword ptr [r13+0x08], r10d
       mov      dword ptr [rbp-0xA4], r10d
       mov      eax, dword ptr [rbp-0xA0]
       jae      G_M000_IG167
       jmp      G_M000_IG184

G_M000_IG169:                ;; offset=0x1A2F
       mov      r13, bword ptr [rbp-0x1B8]
       jmp      G_M000_IG25

G_M000_IG170:                ;; offset=0x1A3B
       add      rcx, 92
       mov      edx, edi
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG199
       mov      ecx, edx
       jmp      G_M000_IG07

G_M000_IG171:                ;; offset=0x1A51
       mov      dword ptr [rbp-0x130], r12d
       mov      dword ptr [rbp-0x12C], eax
       mov      dword ptr [rbp-0x128], r8d
       lea      rdx, [rbp-0x130]
       mov      rcx, r10
       mov      r11, 0x7FF9E87E0528
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0xAC], eax
       mov      r8, gword ptr [r13+0x08]
       mov      edx, eax
       imul     rdx, qword ptr [r13+0x30]
       shr      rdx, 32
       inc      rdx
       mov      ecx, dword ptr [r8+0x08]
       imul     rdx, rcx
       shr      rdx, 32
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG198
       mov      edx, edx
       lea      r8, bword ptr [r8+4*rdx+0x10]
       mov      r8d, dword ptr [r8]
       mov      r13, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0xB0], r10d
       dec      r8d

G_M000_IG172:                ;; offset=0x1AC5
       cmp      dword ptr [r13+0x08], r8d
       jbe      G_M000_IG68
       mov      r8d, r8d
       shl      r8, 5
       lea      r8, bword ptr [r13+r8+0x10]
       mov      r9, r8
       cmp      dword ptr [r9+0x08], eax
       jne      SHORT G_M000_IG173
       mov      bword ptr [rbp-0x1C8], r9
       mov      r8, qword ptr [r9+0x10]
       mov      qword ptr [rbp-0x130], r8
       mov      r8d, dword ptr [r9+0x18]
       mov      dword ptr [rbp-0x128], r8d
       mov      dword ptr [rbp-0x140], r12d
       mov      r11d, dword ptr [rbp-0xF4]
       mov      dword ptr [rbp-0x13C], r11d
       mov      ecx, dword ptr [rbp-0xF8]
       mov      dword ptr [rbp-0x138], ecx
       lea      r8, [rbp-0x140]
       lea      rdx, [rbp-0x130]
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      r11, 0x7FF9E87E0530
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       jne      SHORT G_M000_IG174
       mov      r9, bword ptr [rbp-0x1C8]

G_M000_IG173:                ;; offset=0x1B4F
       mov      r8d, dword ptr [r9+0x0C]
       mov      r10d, dword ptr [rbp-0xB0]
       inc      r10d
       cmp      dword ptr [r13+0x08], r10d
       mov      dword ptr [rbp-0xB0], r10d
       mov      eax, dword ptr [rbp-0xAC]
       jae      G_M000_IG172
       jmp      G_M000_IG184

G_M000_IG174:                ;; offset=0x1B79
       mov      r13, bword ptr [rbp-0x1C8]
       jmp      G_M000_IG61

G_M000_IG175:                ;; offset=0x1B85
       add      rcx, 92
       mov      edx, edi
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG199
       jmp      G_M000_IG63

G_M000_IG176:                ;; offset=0x1B99
       mov      dword ptr [rbp-0x130], r8d
       mov      dword ptr [rbp-0x12C], r9d
       mov      dword ptr [rbp-0x128], edx
       lea      rdx, [rbp-0x130]
       mov      rcx, r13
       mov      r11, 0x7FF9E87E0538
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      esi, eax
       mov      r8, gword ptr [rbp-0x1D8]
       mov      rdx, gword ptr [r8+0x08]
       mov      ecx, esi
       imul     rcx, qword ptr [r8+0x30]
       shr      rcx, 32
       inc      rcx
       mov      r11d, dword ptr [rdx+0x08]
       imul     rcx, r11
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG198
       mov      ecx, ecx
       lea      rdx, bword ptr [rdx+4*rcx+0x10]
       mov      edx, dword ptr [rdx]
       mov      rax, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x1E8], rax
       xor      r10d, r10d
       mov      dword ptr [rbp-0xB8], r10d
       dec      edx

G_M000_IG177:                ;; offset=0x1C14
       cmp      dword ptr [rax+0x08], edx
       jbe      G_M000_IG130
       mov      r8d, edx
       shl      r8, 5
       lea      r8, bword ptr [rax+r8+0x10]
       mov      r9, r8
       cmp      dword ptr [r9+0x08], esi
       jne      SHORT G_M000_IG178
       mov      bword ptr [rbp-0x1E0], r9
       mov      r8, qword ptr [r9+0x10]
       mov      qword ptr [rbp-0x130], r8
       mov      r8d, dword ptr [r9+0x18]
       mov      dword ptr [rbp-0x128], r8d
       mov      r11d, dword ptr [rbp-0x108]
       mov      dword ptr [rbp-0x140], r11d
       mov      ecx, dword ptr [rbp-0x10C]
       mov      dword ptr [rbp-0x13C], ecx
       mov      r8d, dword ptr [rbp-0x110]
       mov      dword ptr [rbp-0x138], r8d
       lea      r8, [rbp-0x140]
       lea      rdx, [rbp-0x130]
       mov      rcx, r13
       mov      r11, 0x7FF9E87E0540
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       jne      SHORT G_M000_IG179
       mov      r9, bword ptr [rbp-0x1E0]

G_M000_IG178:                ;; offset=0x1CA0
       mov      edx, dword ptr [r9+0x0C]
       mov      r10d, dword ptr [rbp-0xB8]
       inc      r10d
       mov      rax, gword ptr [rbp-0x1E8]
       cmp      dword ptr [rax+0x08], r10d
       mov      dword ptr [rbp-0xB8], r10d
       jae      G_M000_IG177
       jmp      G_M000_IG184

G_M000_IG179:                ;; offset=0x1CCB
       mov      rsi, bword ptr [rbp-0x1E0]
       jmp      G_M000_IG82

G_M000_IG180:                ;; offset=0x1CD7
       add      r8, 92
       mov      r10d, dword ptr [rbp-0x100]
       mov      edx, r10d
       sub      edx, dword ptr [r8+0x04]
       jo       G_M000_IG199
       mov      r10d, dword ptr [rbp-0x100]
       jmp      G_M000_IG73

G_M000_IG181:                ;; offset=0x1CFB
       mov      ebx, esi
       mov      rcx, 0x7FF9E88A7C98
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      dword ptr [rsi+0x08], ebx
       mov      rcx, 0x7FF9E899DF28
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       call     [System.SR:get_ArgumentOutOfRange_IndexMustBeLess():System.String]
       mov      r9, rax
       mov      r8, rsi
       mov      rcx, rbx
       mov      rdx, 0x1B99C70B490
       call     [System.ArgumentOutOfRangeException:.ctor(System.String,System.Object,System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG182:                ;; offset=0x1D4C
       mov      rcx, 0x7FF9E8A096A8
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      rcx, rsi
       mov      rdx, 0x1B99C70B320
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rcx, rsi
       call     CORINFO_HELP_THROW
       int3

G_M000_IG183:                ;; offset=0x1D7A
       mov      dword ptr [rbp-0x130], r13d
       mov      dword ptr [rbp-0x12C], r12d
       mov      r12d, dword ptr [rbp-0xE8]
       mov      dword ptr [rbp-0x128], r12d
       lea      rcx, [rbp-0x130]
       call     [System.ThrowHelper:ThrowAddingDuplicateWithKeyArgumentException[SpatialLab.Smoke.Site](SpatialLab.Smoke.Site)]
       int3

G_M000_IG184:                ;; offset=0x1DA4
       call     [System.ThrowHelper:ThrowInvalidOperationException_ConcurrentOperationsNotSupported()]
       int3

G_M000_IG185:                ;; offset=0x1DAB
       lea      rcx, [rbp-0xC8]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0xC8]
       jmp      G_M000_IG90

G_M000_IG186:                ;; offset=0x1DC6
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp+0x1D0], ymm0
       vmovdqu  xmmword ptr [rbp+0x1E8], xmm0
       jmp      G_M000_IG111

G_M000_IG187:                ;; offset=0x1DDF
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 3
       jbe      G_M000_IG198
       add      rsi, 40
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0xD0]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0xD0]
       sub      rcx, r13
       jo       G_M000_IG199
       add      rcx, rdi
       jo       G_M000_IG199
       mov      qword ptr [rsi], rcx
       jmp      G_M000_IG112

G_M000_IG188:                ;; offset=0x1E27
       lea      rcx, [rbp-0xD8]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0xD8]
       jmp      G_M000_IG113

G_M000_IG189:                ;; offset=0x1E42
       mov      ecx, 2
       call     [System.ThrowHelper:ThrowArgumentNullException(int)]
       int3

G_M000_IG190:                ;; offset=0x1E4E
       mov      r9d, dword ptr [r10+0x04]
       add      r9d, -24
       shr      r9d, 3
       movsxd   r8, r9d
       mov      r8d, dword ptr [rax+4*r8]
       shl      r9d, 3
       movsxd   r9, r9d
       add      rax, r9
       jmp      G_M000_IG114

G_M000_IG191:                ;; offset=0x1E70
       call     [System.ThrowHelper:ThrowIndexOutOfRangeException()]
       int3

G_M000_IG192:                ;; offset=0x1E77
       mov      rcx, r8
       call     [System.SpanHelpers:ClearWithoutReferences(byref,nuint)]
       jmp      G_M000_IG115

G_M000_IG193:                ;; offset=0x1E85
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG117

G_M000_IG194:                ;; offset=0x1E93
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 2
       jbe      SHORT G_M000_IG198
       add      rsi, 32
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0xE0]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0xE0]
       sub      rcx, r13
       jo       SHORT G_M000_IG199
       add      rcx, rdi
       jo       SHORT G_M000_IG199
       mov      qword ptr [rsi], rcx
       jmp      G_M000_IG124

G_M000_IG195:                ;; offset=0x1ECF
       cmp      r15d, 2
       je       G_M000_IG125

G_M000_IG196:                ;; offset=0x1ED9
       mov      rsi, gword ptr [rbx+0x20]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      G_M000_IG127

G_M000_IG197:                ;; offset=0x1EE8
       add      r15d, 1
       jo       SHORT G_M000_IG199
       jmp      G_M000_IG89

G_M000_IG198:                ;; offset=0x1EF3
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG199:                ;; offset=0x1EF9
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG200:                ;; offset=0x1EFF
       sub      rsp, 56

G_M000_IG201:                ;; offset=0x1F03
       cmp      gword ptr [rbp+0x220], 0
       je       SHORT G_M000_IG203

G_M000_IG202:                ;; offset=0x1F0D
       mov      rcx, gword ptr [rbp+0x220]
       mov      r11, 0x7FF9E87E04F0
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG203:                ;; offset=0x1F21
       nop

G_M000_IG204:                ;; offset=0x1F22
       vzeroupper
       add      rsp, 56
       ret

; Total bytes of code 7978

; Assembly listing for method SpatialLab.Smoke.SmokeField:Prepare():this (Tier1)
; Emitting BLENDED_CODE for x64 + VEX + EVEX on Windows
; Tier1 code
; optimized code
; optimized using Synthesized PGO
; rbp based frame
; fully interruptible
; with Synthesized PGO: fgCalledCount is 7
; 44 inlinees with PGO data; 209 single block inlinees; 36 inlinees without PGO data

G_M000_IG01:                ;; offset=0x0000
       push     rbp
       push     r15
       push     r14
       push     r13
       push     r12
       push     rdi
       push     rsi
       push     rbx
       sub      rsp, 632
       lea      rbp, [rsp+0x2B0]
       vxorps   xmm4, xmm4, xmm4
       vmovdqu32 zmmword ptr [rbp-0x160], zmm4
       vmovdqu32 zmmword ptr [rbp-0x120], zmm4
       vmovdqu32 zmmword ptr [rbp-0xE0], zmm4
       vmovdqu32 zmmword ptr [rbp-0xA0], zmm4
       vmovdqu  ymmword ptr [rbp-0x60], ymm4
       mov      rbx, rcx

G_M000_IG02:                ;; offset=0x004F
       mov      rsi, gword ptr [rbx+0x10]
       mov      ecx, dword ptr [rsi+0x14]
       xor      edi, edi
       jmp      SHORT G_M000_IG04
       align    [6 bytes for IG03]

G_M000_IG03:                ;; offset=0x0060
       mov      rcx, gword ptr [rsi+0x08]
       cmp      edi, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      eax, edi
       mov      r14, gword ptr [rcx+8*rax+0x10]
       inc      edi
       mov      byte  ptr [r14+0x59], 0

G_M000_IG04:                ;; offset=0x007B
       cmp      edi, dword ptr [rsi+0x10]
       jb       SHORT G_M000_IG03

G_M000_IG05:                ;; offset=0x0080
       xor      esi, esi
       jmp      G_M000_IG14
       align    [0 bytes for IG06]

G_M000_IG06:                ;; offset=0x0087
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG168
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, edi
       sub      r11d, eax
       jo       G_M000_IG197
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, r14d
       sub      eax, r10d
       jo       G_M000_IG197
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      eax, r15d
       sub      eax, r9d
       jo       G_M000_IG197
       cdq
       idiv     edx:eax, ecx
       imul     ecx, eax, 4
       jo       G_M000_IG197
       add      ecx, r10d
       jo       G_M000_IG197
       imul     ecx, ecx, 4
       jo       G_M000_IG197
       add      ecx, r11d
       jo       G_M000_IG197

G_M000_IG07:                ;; offset=0x0111
       cmp      ecx, dword ptr [r8+0x08]
       jae      G_M000_IG196
       mov      ecx, ecx
       mov      rcx, gword ptr [r8+8*rcx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG06

G_M000_IG08:                ;; offset=0x012D
       mov      rdx, rcx

G_M000_IG09:                ;; offset=0x0130
       test     rdx, rdx
       je       SHORT G_M000_IG12
       cmp      byte  ptr [rdx+0x55], 0
       jne      SHORT G_M000_IG12

G_M000_IG10:                ;; offset=0x013B
       cmp      dword ptr [rdx+0x50], 1
       jg       G_M000_IG55

G_M000_IG11:                ;; offset=0x0145
       mov      byte  ptr [rdx+0x59], 1

G_M000_IG12:                ;; offset=0x0149
       cmp      dword ptr [rbx+0x27C], 3
       je       G_M000_IG67

G_M000_IG13:                ;; offset=0x0156
       mov      rsi, qword ptr [rbp-0x1C8]
       inc      esi

G_M000_IG14:                ;; offset=0x015F
       mov      rcx, gword ptr [rbx+0x88]
       cmp      esi, dword ptr [rcx+0x30]
       jge      G_M000_IG85

G_M000_IG15:                ;; offset=0x016F
       mov      rdi, gword ptr [rbx+0x88]
       mov      rax, gword ptr [rdi+0x28]
       test     rax, rax
       je       G_M000_IG26

G_M000_IG16:                ;; offset=0x0183
       mov      rdx, gword ptr [rax+0x08]
       cmp      byte  ptr [rdx], dl
       cmp      esi, dword ptr [rdx+0x30]
       jge      G_M000_IG179
       mov      rdx, gword ptr [rdx+0x10]
       cmp      esi, dword ptr [rdx+0x08]
       jae      G_M000_IG196
       mov      qword ptr [rbp-0x1C8], rsi
       lea      rcx, [rsi+2*rsi]
       lea      rdx, bword ptr [rdx+8*rcx+0x10]
       vmovsd   xmm0, qword ptr [rdx]
       mov      edi, dword ptr [rdx+0x08]
       mov      r14d, dword ptr [rdx+0x0C]
       mov      r15d, dword ptr [rdx+0x10]
       mov      dword ptr [rbp-0x164], edi
       mov      dword ptr [rbp-0x168], r14d
       mov      dword ptr [rbp-0x16C], r15d
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       SHORT G_M000_IG17
       je       G_M000_IG13

G_M000_IG17:                ;; offset=0x01E2
       mov      r13d, edi
       and      r13d, -16
       mov      r12d, r14d
       and      r12d, -16
       mov      eax, r15d
       and      eax, -16
       mov      dword ptr [rbp-0x170], eax
       xor      edx, edx
       sub      edx, dword ptr [rbx+0x274]
       jo       G_M000_IG197
       cmp      r13d, edx
       jl       G_M000_IG21
       cmp      r13d, dword ptr [rbx+0x274]
       jge      G_M000_IG21
       cmp      r12d, 31
       ja       G_M000_IG21
       cmp      eax, -16
       jl       G_M000_IG21
       cmp      eax, 16
       jge      G_M000_IG21
       mov      r8, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x1E8], r8
       mov      edx, r12d
       mov      ecx, eax
       cmp      gword ptr [r8+0x08], 0
       je       G_M000_IG28

G_M000_IG18:                ;; offset=0x0257
       mov      r10, gword ptr [r8+0x18]
       mov      gword ptr [rbp-0x1F8], r10
       test     r10, r10
       jne      G_M000_IG136
       imul     r10d, r13d, 0xFFFFFFFFA5555529
       add      edx, r10d
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      ecx, edx
       mov      rdx, gword ptr [r8+0x08]
       mov      r11d, ecx
       imul     r11, qword ptr [r8+0x30]
       shr      r11, 32
       inc      r11
       mov      r10d, dword ptr [rdx+0x08]
       imul     r11, r10
       shr      r11, 32
       cmp      r11d, dword ptr [rdx+0x08]
       jae      G_M000_IG196
       mov      r11d, r11d
       lea      rdx, bword ptr [rdx+4*r11+0x10]
       mov      edx, dword ptr [rdx]
       mov      r11, gword ptr [r8+0x10]
       xor      r8d, r8d
       mov      dword ptr [rbp-0xE4], r8d
       dec      edx
       cmp      dword ptr [r11+0x08], edx
       jbe      G_M000_IG28
       align    [0 bytes for IG19]

G_M000_IG19:                ;; offset=0x02CA
       mov      edx, edx
       shl      rdx, 5
       lea      r10, bword ptr [r11+rdx+0x10]
       cmp      dword ptr [r10+0x08], ecx
       jne      G_M000_IG27

G_M000_IG20:                ;; offset=0x02DF
       mov      edx, dword ptr [r10+0x10]
       mov      r9d, dword ptr [r10+0x14]
       mov      r8d, dword ptr [r10+0x18]
       cmp      edx, r13d
       jne      G_M000_IG27
       cmp      r9d, r12d
       jne      G_M000_IG27
       cmp      r8d, eax
       mov      eax, dword ptr [rbp-0x170]
       jne      G_M000_IG27

G_M000_IG21:                ;; offset=0x030C
       mov      r13, gword ptr [rbx+0x08]
       mov      r12d, edi
       and      r12d, -16
       mov      eax, r14d
       and      eax, -16
       mov      r8d, r15d
       and      r8d, -16
       mov      dword ptr [rbp-0x178], eax
       mov      dword ptr [rbp-0x17C], r8d
       cmp      gword ptr [r13+0x08], 0
       je       G_M000_IG54

G_M000_IG22:                ;; offset=0x033C
       mov      r10, gword ptr [r13+0x18]
       mov      gword ptr [rbp-0x248], r10
       test     r10, r10
       jne      G_M000_IG164
       imul     edx, r12d, 0xFFFFFFFFA5555529
       add      edx, eax
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      edx, r8d
       mov      rcx, gword ptr [r13+0x08]
       mov      r10d, edx
       imul     r10, qword ptr [r13+0x30]
       shr      r10, 32
       inc      r10
       mov      r11d, dword ptr [rcx+0x08]
       imul     r11, r10
       shr      r11, 32
       cmp      r11d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      r11d, r11d
       lea      rcx, bword ptr [rcx+4*r11+0x10]
       mov      ecx, dword ptr [rcx]
       mov      r11, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0x128], r10d
       dec      ecx
       cmp      dword ptr [r11+0x08], ecx
       jbe      G_M000_IG54
       align    [0 bytes for IG23]

G_M000_IG23:                ;; offset=0x03AF
       mov      ecx, ecx
       shl      rcx, 5
       lea      r13, bword ptr [r11+rcx+0x10]
       cmp      dword ptr [r13+0x08], edx
       jne      G_M000_IG53

G_M000_IG24:                ;; offset=0x03C4
       mov      ecx, dword ptr [r13+0x10]
       mov      r9d, dword ptr [r13+0x14]
       mov      r10d, dword ptr [r13+0x18]
       cmp      ecx, r12d
       jne      G_M000_IG53
       cmp      r9d, eax
       jne      G_M000_IG53
       cmp      r10d, r8d
       jne      G_M000_IG53

G_M000_IG25:                ;; offset=0x03EB
       mov      rcx, gword ptr [r13]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG08
       jmp      G_M000_IG06

G_M000_IG26:                ;; offset=0x03FF
       mov      rcx, 0x7FF9E8D22D80
       call     CORINFO_HELP_NEWSFAST
       mov      r14, rax
       lea      rcx, bword ptr [r14+0x08]
       mov      rdx, rdi
       call     CORINFO_HELP_ASSIGN_REF
       lea      rcx, bword ptr [rdi+0x28]
       mov      rdx, r14
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, r14
       jmp      G_M000_IG16
       align    [0 bytes for IG47]

G_M000_IG27:                ;; offset=0x0431
       mov      edx, dword ptr [r10+0x0C]
       mov      r8d, dword ptr [rbp-0xE4]
       inc      r8d
       cmp      dword ptr [r11+0x08], r8d
       jb       G_M000_IG182
       cmp      dword ptr [r11+0x08], edx
       mov      dword ptr [rbp-0xE4], r8d
       ja       G_M000_IG19

G_M000_IG28:                ;; offset=0x045A
       cmp      dword ptr [rbx+0x244], 0x40000
       jge      G_M000_IG180
       mov      rdx, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x1D8], rdx
       mov      rcx, 0x7FF9E8D00A40
       call     CORINFO_HELP_NEWSFAST
       mov      gword ptr [rbp-0x1E0], rax
       vmovsd   xmm0, qword ptr [rbx+0x1B0]
       mov      dword ptr [rax+0x5C], r13d
       mov      dword ptr [rax+0x60], r12d
       mov      edx, dword ptr [rbp-0x170]
       mov      dword ptr [rax+0x64], edx
       mov      dword ptr [rax+0x50], 16
       mov      rcx, 0x4030000000000000
       mov      qword ptr [rax+0x10], rcx
       mov      rcx, 0x4050000000000000
       mov      qword ptr [rax+0x18], rcx
       mov      byte  ptr [rax+0x54], 0
       vmovsd   qword ptr [rax+0x20], xmm0
       mov      dword ptr [rbp-0x174], edx
       mov      r8, gword ptr [rbp-0x1D8]
       cmp      gword ptr [r8+0x08], 0
       mov      rax, gword ptr [rbp-0x1E0]
       je       G_M000_IG34

G_M000_IG29:                ;; offset=0x04EE
       mov      r8, gword ptr [rbp-0x1D8]
       mov      r10, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x208], r10
       mov      r9, gword ptr [r8+0x18]
       mov      gword ptr [rbp-0x210], r9
       test     r9, r9
       jne      G_M000_IG146
       imul     ecx, r13d, 0xFFFFFFFFA5555529
       add      ecx, r12d
       imul     r11d, ecx, 0xFFFFFFFFA5555529
       mov      edx, dword ptr [rbp-0x174]
       add      r11d, edx

G_M000_IG30:                ;; offset=0x052E
       mov      dword ptr [rbp-0xE8], r11d
       xor      ecx, ecx
       mov      dword ptr [rbp-0xEC], ecx
       mov      r8, gword ptr [rbp-0x1D8]
       mov      rdx, gword ptr [r8+0x08]
       mov      r9d, r11d
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      ecx, dword ptr [rdx+0x08]
       imul     rcx, r9
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG196
       mov      ecx, ecx
       lea      r9, bword ptr [rdx+4*rcx+0x10]
       mov      bword ptr [rbp-0x218], r9
       mov      ecx, dword ptr [r9]
       dec      ecx
       cmp      gword ptr [rbp-0x210], 0
       jne      G_M000_IG150
       mov      r10, gword ptr [rbp-0x208]
       cmp      dword ptr [r10+0x08], ecx
       ja       G_M000_IG39

G_M000_IG31:                ;; offset=0x059D
       mov      r8, gword ptr [rbp-0x1D8]
       cmp      dword ptr [r8+0x40], 0
       jg       G_M000_IG151
       mov      edx, dword ptr [r8+0x38]
       mov      dword ptr [rbp-0xF4], edx
       cmp      dword ptr [r10+0x08], edx
       je       G_M000_IG41

G_M000_IG32:                ;; offset=0x05C3
       mov      edx, dword ptr [rbp-0xF4]
       mov      r10d, edx
       lea      ecx, [r10+0x01]
       mov      dword ptr [r8+0x38], ecx
       mov      rcx, gword ptr [r8+0x10]

G_M000_IG33:                ;; offset=0x05D8
       cmp      r10d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      dword ptr [rbp-0xF8], r10d
       mov      edx, r10d
       shl      rdx, 5
       lea      rcx, bword ptr [rcx+rdx+0x10]
       mov      dword ptr [rcx+0x08], r11d
       mov      r9, bword ptr [rbp-0x218]
       mov      edx, dword ptr [r9]
       dec      edx
       mov      dword ptr [rcx+0x0C], edx
       mov      dword ptr [rcx+0x10], r13d
       mov      dword ptr [rcx+0x14], r12d
       mov      r12d, dword ptr [rbp-0x174]
       mov      dword ptr [rcx+0x18], r12d
       mov      rdx, rax
       call     CORINFO_HELP_ASSIGN_REF
       mov      r13d, dword ptr [rbp-0xF8]
       inc      r13d
       mov      r12, bword ptr [rbp-0x218]
       mov      dword ptr [r12], r13d
       mov      r13, gword ptr [rbp-0x1D8]
       inc      dword ptr [r13+0x44]
       mov      byte  ptr [rbx+0x290], 1
       mov      edx, dword ptr [rbx+0x244]
       add      edx, 1
       jo       G_M000_IG197
       mov      dword ptr [rbx+0x244], edx
       jmp      G_M000_IG21

G_M000_IG34:                ;; offset=0x0664
       mov      rcx, 0x7FFA22DD4D30
       xor      r10d, r10d
       mov      r9d, 72

G_M000_IG35:                ;; offset=0x0677
       mov      r11d, dword ptr [rcx+r10]
       test     r11d, r11d
       jge      SHORT G_M000_IG37

G_M000_IG36:                ;; offset=0x0680
       add      r10, 4
       dec      r9d
       jne      SHORT G_M000_IG35
       jmp      G_M000_IG140

G_M000_IG37:                ;; offset=0x068E
       mov      r10d, r11d

G_M000_IG38:                ;; offset=0x0691
       mov      dword ptr [rbp-0xFC], r10d
       movsxd   rdx, r10d
       mov      rcx, 0x7FF9E88DCC48
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x220], rax
       mov      edx, dword ptr [rbp-0xFC]
       mov      rcx, 0x7FF9E8D0C2D8
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x228], rax
       mov      r10, gword ptr [rbp-0x1D8]
       mov      dword ptr [r10+0x3C], -1
       mov      rax, -1
       mov      ecx, dword ptr [rbp-0xFC]
       xor      edx, edx
       div      rdx:rax, rcx
       inc      rax
       mov      qword ptr [r10+0x30], rax
       lea      rcx, bword ptr [r10+0x08]
       mov      rdx, gword ptr [rbp-0x220]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x1D8]
       lea      rcx, bword ptr [rax+0x10]
       mov      rdx, gword ptr [rbp-0x228]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x1E0]
       jmp      G_M000_IG29

G_M000_IG39:                ;; offset=0x072B
       mov      edx, ecx
       shl      rdx, 5
       mov      gword ptr [rbp-0x208], r10
       lea      rcx, bword ptr [r10+rdx+0x10]
       mov      bword ptr [rbp-0x278], rcx
       cmp      dword ptr [rcx+0x08], r11d
       je       G_M000_IG147

G_M000_IG40:                ;; offset=0x074E
       mov      ecx, dword ptr [rcx+0x0C]
       mov      edx, dword ptr [rbp-0xEC]
       inc      edx
       mov      r10, gword ptr [rbp-0x208]
       cmp      dword ptr [r10+0x08], edx
       jb       G_M000_IG182
       cmp      dword ptr [r10+0x08], ecx
       mov      dword ptr [rbp-0xEC], edx
       mov      r11d, dword ptr [rbp-0xE8]
       ja       SHORT G_M000_IG39
       jmp      G_M000_IG31

G_M000_IG41:                ;; offset=0x0782
       mov      ecx, dword ptr [r8+0x38]
       lea      r10d, [rcx+rcx]
       cmp      r10d, 0x7FFFFFC3
       ja       G_M000_IG152

G_M000_IG42:                ;; offset=0x0797
       mov      ecx, r10d
       call     [System.Collections.HashHelpers:GetPrime(int):int]

G_M000_IG43:                ;; offset=0x07A0
       mov      dword ptr [rbp-0x114], eax
       movsxd   rdx, eax
       mov      rcx, 0x7FF9E8D0C2D8
       call     CORINFO_HELP_NEWARR_1_VC
       mov      gword ptr [rbp-0x230], rax
       mov      r10, gword ptr [rbp-0x1D8]
       mov      r9d, dword ptr [r10+0x38]
       mov      dword ptr [rbp-0x118], r9d
       mov      rcx, gword ptr [r10+0x10]
       mov      rdx, rcx
       mov      gword ptr [rbp-0x238], rdx
       test     rdx, rdx
       je       G_M000_IG161
       mov      rcx, qword ptr [rdx]
       cmp      rcx, qword ptr [rax]
       jne      G_M000_IG158
       cmp      dword ptr [rcx+0x04], 24
       jne      G_M000_IG157
       cmp      r9d, dword ptr [rdx+0x08]
       ja       G_M000_IG156
       cmp      r9d, dword ptr [rax+0x08]
       ja       G_M000_IG155
       mov      r8d, r9d
       movzx    r11, word  ptr [rcx]
       imul     r8, r11
       add      rdx, 16
       lea      r11, bword ptr [rax+0x10]
       test     dword ptr [rcx], 0x1000000
       je       G_M000_IG160
       mov      rax, gword ptr [rbp-0x230]
       cmp      r8, 0x4000
       ja       G_M000_IG159

G_M000_IG44:                ;; offset=0x0845
       mov      rcx, r11
       call     System.Buffer:BulkMoveWithWriteBarrierInternal(byref,byref,nuint)
       cmp      dword ptr [(reloc 0x7ffa487cfa78)], 0
       jne      G_M000_IG154

G_M000_IG45:                ;; offset=0x085A
       mov      edx, dword ptr [rbp-0x114]
       mov      rcx, 0x7FF9E88DCC48
       call     CORINFO_HELP_NEWARR_1_VC
       mov      rdx, rax
       mov      rax, gword ptr [rbp-0x1D8]
       lea      rcx, bword ptr [rax+0x08]
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, -1
       mov      ecx, dword ptr [rbp-0x114]
       xor      edx, edx
       div      rdx:rax, rcx
       inc      rax
       mov      r8, gword ptr [rbp-0x1D8]
       mov      qword ptr [r8+0x30], rax
       xor      ecx, ecx
       mov      edx, dword ptr [rbp-0x118]
       test     edx, edx
       jle      G_M000_IG52

G_M000_IG46:                ;; offset=0x08B5
       mov      rax, gword ptr [rbp-0x230]
       cmp      dword ptr [rax+0x08], edx
       jl       G_M000_IG50

G_M000_IG47:                ;; offset=0x08C5
       mov      r10d, ecx
       shl      r10, 5
       cmp      dword ptr [rax+r10+0x1C], -1
       jl       SHORT G_M000_IG48
       mov      r9d, dword ptr [rax+r10+0x18]
       mov      r11, gword ptr [r8+0x08]
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      edx, dword ptr [r11+0x08]
       imul     rdx, r9
       shr      rdx, 32
       cmp      edx, dword ptr [r11+0x08]
       jae      G_M000_IG196
       mov      edx, edx
       lea      rdx, bword ptr [r11+4*rdx+0x10]
       mov      r11d, dword ptr [rdx]
       dec      r11d
       mov      dword ptr [rax+r10+0x1C], r11d
       lea      r10d, [rcx+0x01]
       mov      dword ptr [rdx], r10d

G_M000_IG48:                ;; offset=0x0918
       inc      ecx
       mov      r10d, dword ptr [rbp-0x118]
       cmp      ecx, r10d
       jl       SHORT G_M000_IG47

G_M000_IG49:                ;; offset=0x0926
       lea      rcx, bword ptr [r8+0x10]
       mov      rdx, rax
       call     CORINFO_HELP_ASSIGN_REF
       mov      rax, gword ptr [rbp-0x1D8]
       mov      rcx, gword ptr [rax+0x08]
       mov      edx, dword ptr [rbp-0xE8]
       mov      r8d, edx
       imul     r8, qword ptr [rax+0x30]
       shr      r8, 32
       inc      r8
       mov      r10d, dword ptr [rcx+0x08]
       imul     r8, r10
       shr      r8, 32
       cmp      r8d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      r8d, r8d
       lea      r9, bword ptr [rcx+4*r8+0x10]
       mov      r8, r9
       mov      bword ptr [rbp-0x218], r8
       mov      r8, rax
       mov      r11d, edx
       mov      rax, gword ptr [rbp-0x1E0]
       jmp      G_M000_IG32

G_M000_IG50:                ;; offset=0x098C
       cmp      ecx, dword ptr [rax+0x08]
       jae      G_M000_IG196
       mov      r10d, ecx
       shl      r10, 5
       lea      r10, bword ptr [rax+r10+0x10]
       mov      bword ptr [rbp-0x280], r10
       cmp      dword ptr [r10+0x0C], -1
       jl       SHORT G_M000_IG51
       mov      r9d, dword ptr [r10+0x08]
       mov      r11, gword ptr [r8+0x08]
       imul     r9, qword ptr [r8+0x30]
       shr      r9, 32
       inc      r9
       mov      r10d, dword ptr [r11+0x08]
       imul     r10, r9
       shr      r10, 32
       cmp      r10d, dword ptr [r11+0x08]
       jae      G_M000_IG196
       mov      r10d, r10d
       lea      r10, bword ptr [r11+4*r10+0x10]
       mov      r9d, dword ptr [r10]
       dec      r9d
       mov      r11, bword ptr [rbp-0x280]
       mov      dword ptr [r11+0x0C], r9d
       lea      r9d, [rcx+0x01]
       mov      dword ptr [r10], r9d

G_M000_IG51:                ;; offset=0x09F9
       inc      ecx
       mov      edx, dword ptr [rbp-0x118]
       cmp      ecx, edx
       jl       SHORT G_M000_IG50
       jmp      G_M000_IG49

G_M000_IG52:                ;; offset=0x0A0A
       mov      rax, gword ptr [rbp-0x230]
       jmp      G_M000_IG49
       align    [0 bytes for IG57]

G_M000_IG53:                ;; offset=0x0A16
       mov      ecx, dword ptr [r13+0x0C]
       mov      r10d, dword ptr [rbp-0x128]
       inc      r10d
       cmp      dword ptr [r11+0x08], r10d
       jb       G_M000_IG182
       cmp      dword ptr [r11+0x08], ecx
       mov      dword ptr [rbp-0x128], r10d
       ja       G_M000_IG23

G_M000_IG54:                ;; offset=0x0A3F
       xor      rdx, rdx
       jmp      G_M000_IG09

G_M000_IG55:                ;; offset=0x0A46
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      r13, gword ptr [rbx+0x08]
       mov      r12d, edi
       and      r12d, -16
       mov      eax, r14d
       and      eax, -16
       mov      r8d, r15d
       and      r8d, -16
       mov      dword ptr [rbp-0x180], eax
       mov      dword ptr [rbp-0x184], r8d
       cmp      gword ptr [r13+0x08], 0
       je       G_M000_IG66

G_M000_IG56:                ;; offset=0x0A7F
       mov      r10, gword ptr [r13+0x18]
       mov      gword ptr [rbp-0x258], r10
       test     r10, r10
       jne      G_M000_IG169
       imul     edx, r12d, 0xFFFFFFFFA5555529
       add      edx, eax
       imul     edx, edx, 0xFFFFFFFFA5555529
       add      edx, r8d
       mov      rcx, gword ptr [r13+0x08]
       mov      r10d, edx
       imul     r10, qword ptr [r13+0x30]
       shr      r10, 32
       inc      r10
       mov      r11d, dword ptr [rcx+0x08]
       imul     r11, r10
       shr      r11, 32
       cmp      r11d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      r11d, r11d
       lea      rcx, bword ptr [rcx+4*r11+0x10]
       mov      ecx, dword ptr [rcx]
       mov      r11, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0x134], r10d
       dec      ecx
       cmp      dword ptr [r11+0x08], ecx
       jbe      G_M000_IG66

G_M000_IG57:                ;; offset=0x0AF2
       mov      ecx, ecx
       shl      rcx, 5
       lea      r13, bword ptr [r11+rcx+0x10]
       cmp      dword ptr [r13+0x08], edx
       jne      G_M000_IG64

G_M000_IG58:                ;; offset=0x0B07
       mov      ecx, dword ptr [r13+0x10]
       mov      r9d, dword ptr [r13+0x14]
       mov      r10d, dword ptr [r13+0x18]
       cmp      ecx, r12d
       jne      G_M000_IG64
       cmp      r9d, eax
       jne      G_M000_IG64
       cmp      r10d, r8d
       jne      G_M000_IG64

G_M000_IG59:                ;; offset=0x0B2E
       mov      rcx, gword ptr [r13]
       cmp      gword ptr [rcx+0x08], 0
       je       G_M000_IG62
       align    [0 bytes for IG60]

G_M000_IG60:                ;; offset=0x0B3D
       mov      rax, gword ptr [rcx+0x08]
       mov      r8, rax
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG173
       mov      eax, dword ptr [rcx+0x5C]
       mov      r10d, dword ptr [rcx+0x60]
       mov      r9d, dword ptr [rcx+0x64]
       mov      ecx, dword ptr [rcx+0x50]
       mov      r11d, ecx
       sar      r11d, 31
       and      r11d, 3
       add      ecx, r11d
       sar      ecx, 2
       mov      r11d, edi
       sub      r11d, eax
       jo       G_M000_IG197
       mov      eax, r11d
       cdq
       idiv     edx:eax, ecx
       mov      r11d, eax
       mov      eax, r14d
       sub      eax, r10d
       jo       G_M000_IG197
       cdq
       idiv     edx:eax, ecx
       mov      r10d, eax
       mov      eax, r15d
       sub      eax, r9d
       jo       G_M000_IG197
       cdq
       idiv     edx:eax, ecx
       imul     edx, eax, 4
       jo       G_M000_IG197
       add      edx, r10d
       jo       G_M000_IG197
       imul     edx, edx, 4
       jo       G_M000_IG197
       add      edx, r11d
       jo       G_M000_IG197

G_M000_IG61:                ;; offset=0x0BC7
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG196
       mov      edx, edx
       mov      rcx, gword ptr [r8+8*rdx+0x10]
       cmp      gword ptr [rcx+0x08], 0
       jne      G_M000_IG60

G_M000_IG62:                ;; offset=0x0BE3
       mov      rdx, rcx

G_M000_IG63:                ;; offset=0x0BE6
       jmp      G_M000_IG10

G_M000_IG64:                ;; offset=0x0BEB
       mov      ecx, dword ptr [r13+0x0C]
       mov      r10d, dword ptr [rbp-0x134]
       inc      r10d
       cmp      dword ptr [r11+0x08], r10d
       jb       G_M000_IG182

G_M000_IG65:                ;; offset=0x0C03
       cmp      dword ptr [r11+0x08], ecx
       mov      dword ptr [rbp-0x134], r10d
       ja       G_M000_IG57

G_M000_IG66:                ;; offset=0x0C14
       xor      rdx, rdx
       jmp      SHORT G_M000_IG63
       align    [0 bytes for IG68]

G_M000_IG67:                ;; offset=0x0C18
       mov      r13d, -4
       jmp      G_M000_IG81

G_M000_IG68:                ;; offset=0x0C23
       mov      r11, gword ptr [r10+0x08]
       mov      rax, gword ptr [r10+0x08]
       cmp      dword ptr [rax+0x08], 4
       je       G_M000_IG178
       mov      eax, dword ptr [r10+0x5C]
       mov      esi, dword ptr [r10+0x60]
       mov      r13d, dword ptr [r10+0x64]
       mov      r10d, dword ptr [r10+0x50]
       mov      edx, r10d
       sar      edx, 31
       and      edx, 3
       add      r10d, edx
       sar      r10d, 2
       mov      r8d, dword ptr [rbp-0x188]
       mov      edx, r8d
       sub      edx, eax
       jo       G_M000_IG197
       mov      eax, edx
       cdq
       idiv     edx:eax, r10d
       mov      dword ptr [rbp-0x140], eax
       mov      r9d, dword ptr [rbp-0x18C]
       mov      eax, r9d
       sub      eax, esi
       jo       G_M000_IG197
       cdq
       idiv     edx:eax, r10d
       mov      esi, eax
       mov      ecx, dword ptr [rbp-0x190]
       mov      eax, ecx
       sub      eax, r13d
       jo       G_M000_IG197
       cdq
       idiv     edx:eax, r10d
       imul     edx, eax, 4
       jo       G_M000_IG197
       add      edx, esi
       jo       G_M000_IG197
       imul     edx, edx, 4
       jo       G_M000_IG197
       add      edx, dword ptr [rbp-0x140]
       jo       G_M000_IG197

G_M000_IG69:                ;; offset=0x0CC6
       cmp      edx, dword ptr [r11+0x08]
       jae      G_M000_IG196
       mov      edx, edx
       mov      r10, gword ptr [r11+8*rdx+0x10]
       cmp      gword ptr [r10+0x08], 0
       jne      G_M000_IG68

G_M000_IG70:                ;; offset=0x0CE2
       mov      rdx, r10

G_M000_IG71:                ;; offset=0x0CE5
       test     rdx, rdx
       je       SHORT G_M000_IG73
       cmp      byte  ptr [rdx+0x55], 0
       jne      SHORT G_M000_IG73
       cmp      dword ptr [rdx+0x50], 1
       jg       G_M000_IG84

G_M000_IG72:                ;; offset=0x0CFA
       mov      byte  ptr [rdx+0x59], 1

G_M000_IG73:                ;; offset=0x0CFE
       mov      esi, dword ptr [rbp-0x40]
       add      esi, 4
       cmp      esi, 4
       mov      eax, esi
       mov      edi, dword ptr [rbp-0x164]
       mov      r13d, dword ptr [rbp-0x3C]
       mov      r14d, dword ptr [rbp-0x168]
       mov      r15d, dword ptr [rbp-0x16C]
       jg       G_M000_IG82

G_M000_IG74:                ;; offset=0x0D27
       mov      dword ptr [rbp-0x3C], r13d
       mov      r8d, edi
       add      r8d, r13d
       jo       G_M000_IG197
       mov      r10d, r14d
       add      r10d, r12d
       jo       G_M000_IG197
       mov      dword ptr [rbp-0x40], eax
       mov      r9d, r15d
       add      r9d, eax
       jo       G_M000_IG197
       mov      dword ptr [rbp-0x188], r8d
       mov      dword ptr [rbp-0x18C], r10d
       mov      dword ptr [rbp-0x190], r9d
       mov      edx, r8d
       and      edx, -16
       mov      ecx, r10d
       and      ecx, -16
       mov      r11d, r9d
       and      r11d, -16
       mov      dword ptr [rbp-0x1B0], edx
       mov      dword ptr [rbp-0x1AC], ecx
       mov      dword ptr [rbp-0x1A8], r11d
       lea      rdx, [rbp-0x1B0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       mov      rax, gword ptr [rbx+0x08]
       mov      gword ptr [rbp-0x260], rax
       mov      r8d, dword ptr [rbp-0x188]
       mov      r10d, r8d
       and      r10d, -16
       mov      r9d, dword ptr [rbp-0x18C]
       mov      r11d, r9d
       and      r11d, -16
       mov      ecx, dword ptr [rbp-0x190]
       mov      edx, ecx
       and      edx, -16
       mov      dword ptr [rbp-0x194], r10d
       mov      dword ptr [rbp-0x198], r11d
       mov      dword ptr [rbp-0x19C], edx
       mov      rsi, gword ptr [rax+0x08]
       test     rsi, rsi
       je       G_M000_IG128

G_M000_IG75:                ;; offset=0x0DF0
       mov      r13, gword ptr [rax+0x18]
       test     r13, r13
       jne      G_M000_IG174
       imul     r13d, r10d, 0xFFFFFFFFA5555529
       add      r13d, r11d
       imul     r13d, r13d, 0xFFFFFFFFA5555529
       add      r13d, edx
       mov      r15d, r13d
       imul     r15, qword ptr [rax+0x30]
       shr      r15, 32
       inc      r15
       mov      r14d, dword ptr [rsi+0x08]
       mov      edi, r14d
       imul     rdi, r15
       shr      rdi, 32
       cmp      edi, r14d
       jae      G_M000_IG196
       mov      edi, edi
       lea      rsi, bword ptr [rsi+4*rdi+0x10]
       mov      esi, dword ptr [rsi]
       mov      rax, gword ptr [rax+0x10]
       xor      edi, edi
       mov      dword ptr [rbp-0x13C], edi
       dec      esi
       cmp      dword ptr [rax+0x08], esi
       jbe      G_M000_IG128
       align    [0 bytes for IG76]

G_M000_IG76:                ;; offset=0x0E58
       mov      esi, esi
       shl      rsi, 5
       lea      rsi, bword ptr [rax+rsi+0x10]
       cmp      dword ptr [rsi+0x08], r13d
       jne      G_M000_IG127

G_M000_IG77:                ;; offset=0x0E6D
       mov      r14d, dword ptr [rsi+0x10]
       mov      r15d, dword ptr [rsi+0x14]
       mov      edi, dword ptr [rsi+0x18]
       cmp      r14d, r10d
       jne      G_M000_IG127
       cmp      r15d, r11d
       jne      G_M000_IG127
       cmp      edi, edx
       jne      G_M000_IG127

G_M000_IG78:                ;; offset=0x0E92
       mov      r10, gword ptr [rsi]
       cmp      gword ptr [r10+0x08], 0
       jne      G_M000_IG68

G_M000_IG79:                ;; offset=0x0EA0
       mov      r9d, dword ptr [rbp-0x18C]
       jmp      G_M000_IG70

G_M000_IG80:                ;; offset=0x0EAC
       add      r13d, 4
       cmp      r13d, 4
       jg       G_M000_IG13

G_M000_IG81:                ;; offset=0x0EBA
       mov      r12d, -4
       mov      edx, edi
       add      edx, r13d
       jo       G_M000_IG197
       jmp      SHORT G_M000_IG83
       align    [0 bytes for IG89]

G_M000_IG82:                ;; offset=0x0ECD
       add      r12d, 4
       cmp      r12d, 4
       jg       SHORT G_M000_IG80

G_M000_IG83:                ;; offset=0x0ED7
       mov      eax, -4
       mov      edx, edi
       add      edx, r13d
       jo       G_M000_IG197
       mov      edx, r14d
       add      edx, r12d
       jo       G_M000_IG197
       jmp      G_M000_IG74

G_M000_IG84:                ;; offset=0x0EF8
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       mov      esi, dword ptr [rbp-0x188]
       mov      dword ptr [rbp-0x1B0], esi
       mov      eax, dword ptr [rbp-0x18C]
       mov      dword ptr [rbp-0x1AC], eax
       mov      r8d, dword ptr [rbp-0x190]
       mov      dword ptr [rbp-0x1A8], r8d
       lea      rdx, [rbp-0x1B0]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Find(SpatialLab.Smoke.Site):SpatialLab.Smoke.SmokeField+Node:this]
       mov      rdx, rax
       cmp      dword ptr [rdx+0x50], 1
       jg       SHORT G_M000_IG84
       jmp      G_M000_IG72

G_M000_IG85:                ;; offset=0x0F45
       cmp      dword ptr [rbx+0x274], 16
       jg       G_M000_IG129

G_M000_IG86:                ;; offset=0x0F52
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:PinOpenings():this]
       xor      r15d, r15d

G_M000_IG87:                ;; offset=0x0F5E
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG183
       xor      r13d, r13d

G_M000_IG88:                ;; offset=0x0F77
       mov      rsi, gword ptr [rbx+0x10]
       mov      r8d, dword ptr [rsi+0x14]
       xor      r14d, r14d
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG92

G_M000_IG89:                ;; offset=0x0F88
       mov      r8, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [r8+0x08]
       jae      G_M000_IG196
       mov      edx, r14d
       mov      r8, gword ptr [r8+8*rdx+0x10]
       mov      r12, r8
       inc      r14d
       vmovsd   xmm0, qword ptr [r12+0x28]
       vdivsd   xmm0, xmm0, qword ptr [r12+0x18]
       vmovsd   qword ptr [r12+0x30], xmm0
       xor      r8d, r8d
       mov      qword ptr [r12+0x48], r8

G_M000_IG90:                ;; offset=0x0FC1
       mov      qword ptr [r12+0x40], r8

G_M000_IG91:                ;; offset=0x0FC6
       mov      qword ptr [r12+0x38], r8
       mov      byte  ptr [r12+0x5A], 0
       mov      word  ptr [r12+0x57], 0
       cmp      r14d, dword ptr [rsi+0x10]
       jb       SHORT G_M000_IG89

G_M000_IG92:                ;; offset=0x0FDF
       xor      r8d, r8d
       mov      qword ptr [rbx+0x130], r8

G_M000_IG93:                ;; offset=0x0FE9
       mov      qword ptr [rbx+0x128], r8

G_M000_IG94:                ;; offset=0x0FF0
       mov      qword ptr [rbx+0x120], r8

G_M000_IG95:                ;; offset=0x0FF7
       mov      qword ptr [rbx+0x118], r8

G_M000_IG96:                ;; offset=0x0FFE
       mov      qword ptr [rbx+0x110], r8

G_M000_IG97:                ;; offset=0x1005
       mov      qword ptr [rbx+0x108], r8

G_M000_IG98:                ;; offset=0x100C
       mov      qword ptr [rbx+0x100], r8

G_M000_IG99:                ;; offset=0x1013
       mov      qword ptr [rbx+0xF8], r8
       mov      r8, qword ptr [rbx+0x1C8]
       mov      rdx, gword ptr [rbx+0x28]
       mov      edx, dword ptr [rdx+0x10]
       add      edx, dword ptr [rbx+0x254]
       jo       G_M000_IG197
       movsxd   rdx, edx
       add      r8, rdx
       jo       G_M000_IG197
       mov      qword ptr [rbx+0x1C8], r8
       xor      r8d, r8d
       mov      qword ptr [rbp-0x58], r8
       cmp      dword ptr [rbx+0x250], 1
       je       SHORT G_M000_IG105

G_M000_IG100:                ;; offset=0x1057
       mov      rsi, gword ptr [rbx+0x28]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d

G_M000_IG101:                ;; offset=0x1061
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG184
       mov      r8, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [r8+0x08]
       jae      G_M000_IG196
       lea      rdx, [r14+4*r14]

G_M000_IG102:                ;; offset=0x107D
       vmovdqu  ymm0, ymmword ptr [r8+8*rdx+0x10]
       vmovdqu  ymmword ptr [rbp-0xA8], ymm0
       mov      rcx, qword ptr [r8+8*rdx+0x30]
       mov      qword ptr [rbp-0x88], rcx

G_M000_IG103:                ;; offset=0x1098
       inc      r14d
       lea      r8, [rbp-0x58]
       lea      rdx, [rbp-0xA8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG101

G_M000_IG104:                ;; offset=0x10B4
       call     [System.ThrowHelper:ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion()]
       int3

G_M000_IG105:                ;; offset=0x10BB
       mov      rcx, 0x7FF9E8D29A08
       call     CORINFO_HELP_NEWSFAST
       mov      r12, rax
       mov      rcx, r12
       mov      edx, -2
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:.ctor(int):this]
       lea      rcx, bword ptr [r12+0x08]
       mov      rdx, rbx
       call     CORINFO_HELP_ASSIGN_REF
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField+<EnumerateFaces>d__58:System.Collections.Generic.IEnumerable<SpatialLab.Smoke.SmokeField.Face>.GetEnumerator():System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:this]
       mov      gword ptr [rbp-0x1D0], rax

G_M000_IG106:                ;; offset=0x10F8
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      r11, 0x7FF9E87E0558
       call     [r11]System.Collections.IEnumerator:MoveNext():bool:this
       test     eax, eax
       je       SHORT G_M000_IG108

G_M000_IG107:                ;; offset=0x1110
       lea      rdx, [rbp-0x80]
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      r11, 0x7FF9E87E0560
       call     [r11]System.Collections.Generic.IEnumerator`1[SpatialLab.Smoke.SmokeField+Face]:get_Current():SpatialLab.Smoke.SmokeField+Face:this
       lea      r8, [rbp-0x58]
       lea      rdx, [rbp-0x80]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:<Prepare>g__Transfer|34_0(SpatialLab.Smoke.SmokeField+Face,byref):this]
       jmp      SHORT G_M000_IG106

G_M000_IG108:                ;; offset=0x113B
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      r11, 0x7FF9E87E0568
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG109:                ;; offset=0x114F
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG185

G_M000_IG110:                ;; offset=0x115C
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG186
       xor      r13d, r13d

G_M000_IG111:                ;; offset=0x116C
       mov      rdx, gword ptr [rbx+0x20]
       inc      dword ptr [rdx+0x14]
       mov      ecx, dword ptr [rdx+0x10]
       xor      eax, eax
       mov      dword ptr [rdx+0x10], eax
       test     ecx, ecx
       jle      SHORT G_M000_IG113
       mov      rdx, gword ptr [rdx+0x08]
       test     rdx, rdx
       je       G_M000_IG187
       lea      rax, bword ptr [rdx+0x10]
       xor      r8d, r8d
       mov      r10, qword ptr [rdx]
       cmp      dword ptr [r10+0x04], 24
       jne      G_M000_IG188

G_M000_IG112:                ;; offset=0x11A1
       mov      r9d, r8d
       neg      r9d
       test     r8d, r8d
       jg       G_M000_IG189
       test     r9d, r9d
       jl       G_M000_IG189
       lea      r8d, [r9+rcx]
       cmp      r8d, dword ptr [rdx+0x08]
       ja       G_M000_IG189
       movzx    rdx, word  ptr [r10]
       mov      r8d, r9d
       imul     r8, rdx
       add      r8, rax
       mov      ecx, ecx
       imul     rdx, rcx
       test     dword ptr [r10], 0x1000000
       je       G_M000_IG190
       shr      rdx, 3
       mov      rcx, r8
       call     [System.SpanHelpers:ClearWithReferences(byref,nuint)]

G_M000_IG113:                ;; offset=0x11F5
       cmp      dword ptr [rbx+0x27C], 2
       jne      SHORT G_M000_IG121

G_M000_IG114:                ;; offset=0x11FE
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      SHORT G_M000_IG116

G_M000_IG115:                ;; offset=0x120A
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG104

G_M000_IG116:                ;; offset=0x1213
       cmp      r14d, dword ptr [rsi+0x10]
       jae      SHORT G_M000_IG121

G_M000_IG117:                ;; offset=0x1219
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      eax, r14d
       mov      r12, gword ptr [rcx+8*rax+0x10]
       inc      r14d
       cmp      dword ptr [r12+0x50], 1
       jle      SHORT G_M000_IG115

G_M000_IG118:                ;; offset=0x123A
       mov      rcx, r12
       call     [SpatialLab.Smoke.SmokeField:Request(SpatialLab.Smoke.SmokeField+Node):bool]
       test     eax, eax
       je       SHORT G_M000_IG115

G_M000_IG119:                ;; offset=0x1247
       mov      rcx, gword ptr [rbx+0x20]
       inc      dword ptr [rcx+0x14]
       mov      rdx, gword ptr [rcx+0x08]
       mov      eax, dword ptr [rcx+0x10]
       cmp      dword ptr [rdx+0x08], eax
       jbe      G_M000_IG191

G_M000_IG120:                ;; offset=0x125E
       lea      r8d, [rax+0x01]
       mov      dword ptr [rcx+0x10], r8d
       mov      ecx, eax
       lea      rcx, bword ptr [rdx+8*rcx+0x10]
       mov      rdx, r12
       call     CORINFO_HELP_ASSIGN_REF
       jmp      SHORT G_M000_IG115

G_M000_IG121:                ;; offset=0x1277
       cmp      byte  ptr [rbx+0x294], 0
       jne      G_M000_IG192

G_M000_IG122:                ;; offset=0x1284
       mov      rcx, gword ptr [rbx+0x20]
       cmp      dword ptr [rcx+0x10], 0
       jne      G_M000_IG193

G_M000_IG123:                ;; offset=0x1292
       mov      rax, qword ptr [rbx+0x1C0]
       add      rax, qword ptr [rbp-0x58]
       jo       G_M000_IG197
       mov      qword ptr [rbx+0x1C0], rax

G_M000_IG124:                ;; offset=0x12AA
       vzeroupper
       add      rsp, 632
       pop      rbx
       pop      rsi
       pop      rdi
       pop      r12
       pop      r13
       pop      r14
       pop      r15
       pop      rbp
       ret

G_M000_IG125:                ;; offset=0x12C1
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG195

G_M000_IG126:                ;; offset=0x12CB
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      edx, r14d
       mov      r12, gword ptr [rcx+8*rdx+0x10]
       inc      r14d
       mov      rcx, rbx
       mov      rdx, r12
       call     [SpatialLab.Smoke.SmokeField:Split(SpatialLab.Smoke.SmokeField+Node):this]
       cmp      edi, dword ptr [rsi+0x14]
       je       SHORT G_M000_IG125
       jmp      G_M000_IG104

G_M000_IG127:                ;; offset=0x12FA
       mov      esi, dword ptr [rsi+0x0C]
       mov      edi, dword ptr [rbp-0x13C]
       inc      edi
       cmp      dword ptr [rax+0x08], edi
       jb       G_M000_IG182
       cmp      dword ptr [rax+0x08], esi
       mov      dword ptr [rbp-0x13C], edi
       ja       G_M000_IG76

G_M000_IG128:                ;; offset=0x131D
       xor      rdx, rdx
       mov      r9d, dword ptr [rbp-0x18C]
       jmp      G_M000_IG71

G_M000_IG129:                ;; offset=0x132B
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Connect():this]
       mov      rsi, gword ptr [rbx+0x10]
       mov      edi, dword ptr [rsi+0x14]
       xor      ecx, ecx
       xor      r14d, r14d
       jmp      G_M000_IG133

G_M000_IG130:                ;; offset=0x1345
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp-0x50]
       xor      r8d, r8d
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp-0x50]
       lea      rdx, [rbp-0xC8]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xC8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       lea      rdx, [rbp-0x50]
       xor      r8d, r8d
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp-0x50]
       lea      rdx, [rbp-0xD8]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xD8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp-0x50]
       mov      r8d, 1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp-0x50]
       lea      rdx, [rbp-0xC8]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xC8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       lea      rdx, [rbp-0x50]
       mov      r8d, 1
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp-0x50]
       lea      rdx, [rbp-0xD8]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xD8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]
       mov      r9d, dword ptr [r15+0x50]
       lea      rdx, [rbp-0x50]
       mov      r8d, 2
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp-0x50]
       lea      rdx, [rbp-0xC8]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xC8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]
       lea      rcx, bword ptr [r15+0x5C]

G_M000_IG131:                ;; offset=0x1482
       lea      rdx, [rbp-0x50]
       mov      r8d, 2
       mov      r9d, -1
       call     [SpatialLab.Smoke.Site:Shift(int,int):SpatialLab.Smoke.Site:this]
       lea      rcx, [rbp-0x50]
       lea      rdx, [rbp-0xD8]
       mov      r8d, 16
       call     [SpatialLab.Smoke.Site:Align(int):SpatialLab.Smoke.Site:this]
       lea      rdx, [rbp-0xD8]
       mov      rcx, rbx
       call     [SpatialLab.Smoke.SmokeField:Root(SpatialLab.Smoke.Site):this]

G_M000_IG132:                ;; offset=0x14BF
       cmp      edi, dword ptr [rsi+0x14]
       jne      G_M000_IG104

G_M000_IG133:                ;; offset=0x14C8
       cmp      r14d, dword ptr [rsi+0x10]
       jae      G_M000_IG86

G_M000_IG134:                ;; offset=0x14D2
       mov      rcx, gword ptr [rsi+0x08]
       cmp      r14d, dword ptr [rcx+0x08]
       jae      G_M000_IG196
       mov      r9d, r14d
       mov      rcx, gword ptr [rcx+8*r9+0x10]
       mov      r15, rcx
       inc      r14d
       vmovsd   xmm0, qword ptr [r15+0x28]
       vxorps   xmm1, xmm1, xmm1
       vucomisd xmm0, xmm1
       jp       G_M000_IG130
       jne      G_M000_IG130

G_M000_IG135:                ;; offset=0x1508
       cmp      byte  ptr [r15+0x59], 0
       je       SHORT G_M000_IG132
       jmp      G_M000_IG130

G_M000_IG136:                ;; offset=0x1514
       mov      dword ptr [rbp-0x1B0], r13d
       mov      dword ptr [rbp-0x1AC], edx
       mov      dword ptr [rbp-0x1A8], ecx
       lea      rdx, [rbp-0x1B0]
       mov      rcx, r10
       mov      r11, 0x7FF9E87E0570
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0xDC], eax
       mov      r8, gword ptr [rbp-0x1E8]
       mov      rdx, gword ptr [r8+0x08]
       mov      ecx, eax
       imul     rcx, qword ptr [r8+0x30]
       shr      rcx, 32
       inc      rcx
       mov      r11d, dword ptr [rdx+0x08]
       imul     rcx, r11
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG196
       mov      ecx, ecx
       lea      rdx, bword ptr [rdx+4*rcx+0x10]
       mov      edx, dword ptr [rdx]
       mov      r10, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x200], r10
       xor      r9d, r9d
       mov      dword ptr [rbp-0xE0], r9d
       dec      edx

G_M000_IG137:                ;; offset=0x1592
       cmp      dword ptr [r10+0x08], edx
       jbe      G_M000_IG139
       mov      r8d, edx
       shl      r8, 5
       lea      r8, bword ptr [r10+r8+0x10]
       mov      r11, r8
       cmp      dword ptr [r11+0x08], eax
       jne      SHORT G_M000_IG138
       mov      bword ptr [rbp-0x1F0], r11
       mov      r8, qword ptr [r11+0x10]
       mov      qword ptr [rbp-0x1B0], r8
       mov      r8d, dword ptr [r11+0x18]
       mov      dword ptr [rbp-0x1A8], r8d
       mov      dword ptr [rbp-0x1C0], r13d
       mov      dword ptr [rbp-0x1BC], r12d
       mov      ecx, dword ptr [rbp-0x170]
       mov      dword ptr [rbp-0x1B8], ecx
       lea      r8, [rbp-0x1C0]
       lea      rdx, [rbp-0x1B0]
       mov      rcx, gword ptr [rbp-0x1F8]
       mov      r11, 0x7FF9E87E0578
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       mov      r11, bword ptr [rbp-0x1F0]
       jne      G_M000_IG21

G_M000_IG138:                ;; offset=0x1619
       mov      edx, dword ptr [r11+0x0C]
       mov      r9d, dword ptr [rbp-0xE0]
       inc      r9d
       mov      r10, gword ptr [rbp-0x200]
       cmp      dword ptr [r10+0x08], r9d
       mov      dword ptr [rbp-0xE0], r9d
       mov      eax, dword ptr [rbp-0xDC]
       jae      G_M000_IG137
       jmp      G_M000_IG182

G_M000_IG139:                ;; offset=0x164A
       mov      eax, dword ptr [rbp-0x170]
       jmp      G_M000_IG28

G_M000_IG140:                ;; offset=0x1655
       mov      r10d, 1
       jmp      SHORT G_M000_IG143

G_M000_IG141:                ;; offset=0x165D
       mov      dword ptr [rbp-0x100], r10d
       mov      ecx, r10d
       call     [System.Collections.HashHelpers:IsPrime(int):bool]
       test     eax, eax
       je       SHORT G_M000_IG142
       mov      ecx, dword ptr [rbp-0x100]
       lea      r8d, [rcx-0x01]
       mov      edx, 0x288DF0CB
       mov      eax, edx
       imul     edx:eax, r8d
       mov      eax, edx
       shr      eax, 31
       sar      edx, 4
       add      edx, eax
       imul     edx, edx, 101
       sub      r8d, edx
       mov      dword ptr [rbp-0x100], ecx
       jne      SHORT G_M000_IG144

G_M000_IG142:                ;; offset=0x169D
       mov      ecx, dword ptr [rbp-0x100]
       add      ecx, 2
       mov      r10d, ecx
       mov      rax, gword ptr [rbp-0x1E0]

G_M000_IG143:                ;; offset=0x16B0
       cmp      r10d, 0x7FFFFFFF
       jl       SHORT G_M000_IG141
       jmp      SHORT G_M000_IG145

G_M000_IG144:                ;; offset=0x16BB
       mov      ecx, dword ptr [rbp-0x100]
       mov      eax, ecx
       mov      r10d, eax
       jmp      G_M000_IG38

G_M000_IG145:                ;; offset=0x16CB
       xor      ecx, ecx
       xor      r10d, r10d
       jmp      G_M000_IG38

G_M000_IG146:                ;; offset=0x16D5
       mov      dword ptr [rbp-0x1B0], r13d
       mov      dword ptr [rbp-0x1AC], r12d
       mov      edx, dword ptr [rbp-0x174]
       mov      dword ptr [rbp-0x1A8], edx
       lea      rdx, [rbp-0x1B0]
       mov      rcx, r9
       mov      r11, 0x7FF9E87E0588
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      r11d, eax
       mov      rax, gword ptr [rbp-0x1E0]
       jmp      G_M000_IG30

G_M000_IG147:                ;; offset=0x1715
       mov      rdx, qword ptr [rcx+0x10]
       mov      qword ptr [rbp-0x110], rdx
       mov      edx, dword ptr [rcx+0x18]
       mov      dword ptr [rbp-0x108], edx
       mov      dword ptr [rbp-0x1B0], r13d
       mov      dword ptr [rbp-0x1AC], r12d
       mov      edx, dword ptr [rbp-0x174]
       mov      dword ptr [rbp-0x1A8], edx
       lea      rdx, [rbp-0x1B0]
       lea      rcx, [rbp-0x110]
       call     [SpatialLab.Smoke.Site:Equals(SpatialLab.Smoke.Site):bool:this]
       test     eax, eax
       mov      rax, gword ptr [rbp-0x1E0]
       mov      rcx, bword ptr [rbp-0x278]
       je       G_M000_IG40
       jmp      G_M000_IG181

G_M000_IG148:                ;; offset=0x1772
       mov      edx, ecx
       shl      rdx, 5
       cmp      dword ptr [r10+rdx+0x18], r11d
       jne      G_M000_IG149
       mov      dword ptr [rbp-0xF0], ecx
       mov      edx, ecx
       shl      rdx, 5
       mov      gword ptr [rbp-0x208], r10
       mov      r11, qword ptr [r10+rdx+0x20]
       mov      qword ptr [rbp-0x1B0], r11
       mov      r11d, dword ptr [r10+rdx+0x28]
       mov      dword ptr [rbp-0x1A8], r11d
       mov      dword ptr [rbp-0x1C0], r13d
       mov      dword ptr [rbp-0x1BC], r12d
       mov      r11d, dword ptr [rbp-0x174]
       mov      dword ptr [rbp-0x1B8], r11d
       lea      r8, [rbp-0x1C0]
       lea      rdx, [rbp-0x1B0]
       mov      rcx, gword ptr [rbp-0x210]
       mov      r11, 0x7FF9E87E0580
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       mov      rax, gword ptr [rbp-0x1E0]
       mov      ecx, dword ptr [rbp-0xF0]
       mov      r10, gword ptr [rbp-0x208]
       jne      G_M000_IG181

G_M000_IG149:                ;; offset=0x1808
       mov      ecx, ecx
       shl      rcx, 5
       mov      ecx, dword ptr [r10+rcx+0x1C]
       mov      edx, dword ptr [rbp-0xEC]
       inc      edx
       cmp      dword ptr [r10+0x08], edx
       mov      gword ptr [rbp-0x208], r10
       mov      dword ptr [rbp-0xEC], edx
       mov      r11d, dword ptr [rbp-0xE8]
       jb       G_M000_IG182

G_M000_IG150:                ;; offset=0x1839
       mov      r10, gword ptr [rbp-0x208]
       cmp      dword ptr [r10+0x08], ecx
       ja       G_M000_IG148
       jmp      G_M000_IG31

G_M000_IG151:                ;; offset=0x184F
       mov      ecx, dword ptr [r8+0x3C]
       mov      edx, dword ptr [r8+0x3C]
       cmp      edx, dword ptr [r10+0x08]
       jae      G_M000_IG196
       shl      rdx, 5
       mov      edx, dword ptr [r10+rdx+0x1C]
       neg      edx
       add      edx, -3
       mov      dword ptr [r8+0x3C], edx
       dec      dword ptr [r8+0x40]
       mov      edx, ecx
       mov      rcx, r10
       mov      r10d, edx
       jmp      G_M000_IG33

G_M000_IG152:                ;; offset=0x1884
       cmp      ecx, 0x7FFFFFC3
       jge      SHORT G_M000_IG153
       mov      r9d, 0x7FFFFFC3
       mov      eax, r9d
       jmp      G_M000_IG43

G_M000_IG153:                ;; offset=0x189A
       jmp      G_M000_IG42

G_M000_IG154:                ;; offset=0x189F
       call     CORINFO_HELP_POLL_GC
       jmp      G_M000_IG45

G_M000_IG155:                ;; offset=0x18A9
       jmp      SHORT G_M000_IG162

G_M000_IG156:                ;; offset=0x18AB
       jmp      SHORT G_M000_IG162

G_M000_IG157:                ;; offset=0x18AD
       jmp      SHORT G_M000_IG162

G_M000_IG158:                ;; offset=0x18AF
       jmp      SHORT G_M000_IG162

G_M000_IG159:                ;; offset=0x18B1
       mov      rcx, r11
       call     [System.Buffer:BulkMoveWithWriteBarrierBatch(byref,byref,nuint)]
       jmp      G_M000_IG45

G_M000_IG160:                ;; offset=0x18BF
       mov      rcx, r11
       call     [System.SpanHelpers:Memmove(byref,byref,nuint)]
       jmp      G_M000_IG45

G_M000_IG161:                ;; offset=0x18CD
       xor      ecx, ecx
       mov      dword ptr [rbp-0x11C], ecx
       jmp      SHORT G_M000_IG163

G_M000_IG162:                ;; offset=0x18D7
       mov      rcx, rdx
       xor      edx, edx
       call     [System.Array:GetLowerBound(int):int:this]
       mov      dword ptr [rbp-0x11C], eax
       mov      rax, gword ptr [rbp-0x230]

G_M000_IG163:                ;; offset=0x18EF
       mov      rcx, rax
       xor      edx, edx
       call     [System.Array:GetLowerBound(int):int:this]
       mov      r9d, eax
       mov      eax, dword ptr [rbp-0x118]
       mov      dword ptr [rsp+0x20], eax
       xor      ecx, ecx
       mov      dword ptr [rsp+0x28], ecx
       mov      rcx, gword ptr [rbp-0x238]
       mov      edx, dword ptr [rbp-0x11C]
       mov      r8, gword ptr [rbp-0x230]
       call     [System.Array:CopyImpl(System.Array,int,System.Array,int,int,bool)]
       jmp      G_M000_IG45

G_M000_IG164:                ;; offset=0x192C
       mov      dword ptr [rbp-0x1B0], r12d
       mov      dword ptr [rbp-0x1AC], eax
       mov      dword ptr [rbp-0x1A8], r8d
       lea      rdx, [rbp-0x1B0]
       mov      rcx, r10
       mov      r11, 0x7FF9E87E0590
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0x120], eax
       mov      r8, gword ptr [r13+0x08]
       mov      edx, eax
       imul     rdx, qword ptr [r13+0x30]
       shr      rdx, 32
       inc      rdx
       mov      ecx, dword ptr [r8+0x08]
       imul     rdx, rcx
       shr      rdx, 32
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG196
       mov      edx, edx
       lea      r8, bword ptr [r8+4*rdx+0x10]
       mov      r8d, dword ptr [r8]
       mov      r13, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0x124], r10d
       dec      r8d

G_M000_IG165:                ;; offset=0x19A0
       cmp      dword ptr [r13+0x08], r8d
       jbe      G_M000_IG54
       mov      r8d, r8d
       shl      r8, 5
       lea      r8, bword ptr [r13+r8+0x10]
       mov      r9, r8
       cmp      dword ptr [r9+0x08], eax
       jne      SHORT G_M000_IG166
       mov      bword ptr [rbp-0x240], r9
       mov      r8, qword ptr [r9+0x10]
       mov      qword ptr [rbp-0x1B0], r8
       mov      r8d, dword ptr [r9+0x18]
       mov      dword ptr [rbp-0x1A8], r8d
       mov      dword ptr [rbp-0x1C0], r12d
       mov      r11d, dword ptr [rbp-0x178]
       mov      dword ptr [rbp-0x1BC], r11d
       mov      ecx, dword ptr [rbp-0x17C]
       mov      dword ptr [rbp-0x1B8], ecx
       lea      r8, [rbp-0x1C0]
       lea      rdx, [rbp-0x1B0]
       mov      rcx, gword ptr [rbp-0x248]
       mov      r11, 0x7FF9E87E0598
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       jne      SHORT G_M000_IG167
       mov      r9, bword ptr [rbp-0x240]

G_M000_IG166:                ;; offset=0x1A2A
       mov      r8d, dword ptr [r9+0x0C]
       mov      r10d, dword ptr [rbp-0x124]
       inc      r10d
       cmp      dword ptr [r13+0x08], r10d
       mov      dword ptr [rbp-0x124], r10d
       mov      eax, dword ptr [rbp-0x120]
       jae      G_M000_IG165
       jmp      G_M000_IG182

G_M000_IG167:                ;; offset=0x1A54
       mov      r13, bword ptr [rbp-0x240]
       jmp      G_M000_IG25

G_M000_IG168:                ;; offset=0x1A60
       add      rcx, 92
       mov      edx, r14d
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG197
       mov      ecx, edx
       jmp      G_M000_IG07

G_M000_IG169:                ;; offset=0x1A77
       mov      dword ptr [rbp-0x1B0], r12d
       mov      dword ptr [rbp-0x1AC], eax
       mov      dword ptr [rbp-0x1A8], r8d
       lea      rdx, [rbp-0x1B0]
       mov      rcx, r10
       mov      r11, 0x7FF9E87E05A0
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      dword ptr [rbp-0x12C], eax
       mov      r8, gword ptr [r13+0x08]
       mov      edx, eax
       imul     rdx, qword ptr [r13+0x30]
       shr      rdx, 32
       inc      rdx
       mov      ecx, dword ptr [r8+0x08]
       imul     rdx, rcx
       shr      rdx, 32
       cmp      edx, dword ptr [r8+0x08]
       jae      G_M000_IG196
       mov      edx, edx
       lea      r8, bword ptr [r8+4*rdx+0x10]
       mov      r8d, dword ptr [r8]
       mov      r13, gword ptr [r13+0x10]
       xor      r10d, r10d
       mov      dword ptr [rbp-0x130], r10d
       dec      r8d

G_M000_IG170:                ;; offset=0x1AEB
       cmp      dword ptr [r13+0x08], r8d
       jbe      G_M000_IG66
       mov      r8d, r8d
       shl      r8, 5
       lea      r8, bword ptr [r13+r8+0x10]
       mov      r9, r8
       cmp      dword ptr [r9+0x08], eax
       jne      SHORT G_M000_IG171
       mov      bword ptr [rbp-0x250], r9
       mov      r8, qword ptr [r9+0x10]
       mov      qword ptr [rbp-0x1B0], r8
       mov      r8d, dword ptr [r9+0x18]
       mov      dword ptr [rbp-0x1A8], r8d
       mov      dword ptr [rbp-0x1C0], r12d
       mov      r11d, dword ptr [rbp-0x180]
       mov      dword ptr [rbp-0x1BC], r11d
       mov      ecx, dword ptr [rbp-0x184]
       mov      dword ptr [rbp-0x1B8], ecx
       lea      r8, [rbp-0x1C0]
       lea      rdx, [rbp-0x1B0]
       mov      rcx, gword ptr [rbp-0x258]
       mov      r11, 0x7FF9E87E05A8
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       jne      SHORT G_M000_IG172
       mov      r9, bword ptr [rbp-0x250]

G_M000_IG171:                ;; offset=0x1B75
       mov      r8d, dword ptr [r9+0x0C]
       mov      r10d, dword ptr [rbp-0x130]
       inc      r10d
       cmp      dword ptr [r13+0x08], r10d
       mov      dword ptr [rbp-0x130], r10d
       mov      eax, dword ptr [rbp-0x12C]
       jae      G_M000_IG170
       jmp      G_M000_IG182

G_M000_IG172:                ;; offset=0x1B9F
       mov      r13, bword ptr [rbp-0x250]
       jmp      G_M000_IG59

G_M000_IG173:                ;; offset=0x1BAB
       add      rcx, 92
       mov      edx, r14d
       sub      edx, dword ptr [rcx+0x04]
       jo       G_M000_IG197
       jmp      G_M000_IG61

G_M000_IG174:                ;; offset=0x1BC0
       mov      dword ptr [rbp-0x1B0], r10d
       mov      dword ptr [rbp-0x1AC], r11d
       mov      dword ptr [rbp-0x1A8], edx
       lea      rdx, [rbp-0x1B0]
       mov      rcx, r13
       mov      r11, 0x7FF9E87E05B0
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:GetHashCode(SpatialLab.Smoke.Site):int:this
       mov      esi, eax
       mov      r8, gword ptr [rbp-0x260]
       mov      rdx, gword ptr [r8+0x08]
       mov      ecx, esi
       imul     rcx, qword ptr [r8+0x30]
       shr      rcx, 32
       inc      rcx
       mov      r11d, dword ptr [rdx+0x08]
       imul     rcx, r11
       shr      rcx, 32
       cmp      ecx, dword ptr [rdx+0x08]
       jae      G_M000_IG196
       mov      ecx, ecx
       lea      rdx, bword ptr [rdx+4*rcx+0x10]
       mov      edx, dword ptr [rdx]
       mov      rax, gword ptr [r8+0x10]
       mov      gword ptr [rbp-0x270], rax
       xor      r10d, r10d
       mov      dword ptr [rbp-0x138], r10d
       dec      edx

G_M000_IG175:                ;; offset=0x1C3B
       cmp      dword ptr [rax+0x08], edx
       jbe      G_M000_IG128
       mov      r8d, edx
       shl      r8, 5
       lea      r8, bword ptr [rax+r8+0x10]
       mov      r9, r8
       cmp      dword ptr [r9+0x08], esi
       jne      SHORT G_M000_IG176
       mov      bword ptr [rbp-0x268], r9
       mov      r8, qword ptr [r9+0x10]
       mov      qword ptr [rbp-0x1B0], r8
       mov      r8d, dword ptr [r9+0x18]
       mov      dword ptr [rbp-0x1A8], r8d
       mov      r11d, dword ptr [rbp-0x194]
       mov      dword ptr [rbp-0x1C0], r11d
       mov      ecx, dword ptr [rbp-0x198]
       mov      dword ptr [rbp-0x1BC], ecx
       mov      r8d, dword ptr [rbp-0x19C]
       mov      dword ptr [rbp-0x1B8], r8d
       lea      r8, [rbp-0x1C0]
       lea      rdx, [rbp-0x1B0]
       mov      rcx, r13
       mov      r11, 0x7FF9E87E05B8
       call     [r11]System.Collections.Generic.IEqualityComparer`1[SpatialLab.Smoke.Site]:Equals(SpatialLab.Smoke.Site,SpatialLab.Smoke.Site):bool:this
       test     eax, eax
       jne      SHORT G_M000_IG177
       mov      r9, bword ptr [rbp-0x268]

G_M000_IG176:                ;; offset=0x1CC7
       mov      edx, dword ptr [r9+0x0C]
       mov      r10d, dword ptr [rbp-0x138]
       inc      r10d
       mov      rax, gword ptr [rbp-0x270]
       cmp      dword ptr [rax+0x08], r10d
       mov      dword ptr [rbp-0x138], r10d
       jae      G_M000_IG175
       jmp      G_M000_IG182

G_M000_IG177:                ;; offset=0x1CF2
       mov      rsi, bword ptr [rbp-0x268]
       jmp      G_M000_IG78

G_M000_IG178:                ;; offset=0x1CFE
       add      r10, 92
       mov      r9d, dword ptr [rbp-0x18C]
       mov      edx, r9d
       sub      edx, dword ptr [r10+0x04]
       jo       G_M000_IG197
       mov      r9d, dword ptr [rbp-0x18C]
       jmp      G_M000_IG69

G_M000_IG179:                ;; offset=0x1D22
       mov      ebx, esi
       mov      rcx, 0x7FF9E88A7C98
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      dword ptr [rsi+0x08], ebx
       mov      rcx, 0x7FF9E899DF28
       call     CORINFO_HELP_NEWSFAST
       mov      rbx, rax
       call     [System.SR:get_ArgumentOutOfRange_IndexMustBeLess():System.String]
       mov      r9, rax
       mov      r8, rsi
       mov      rcx, rbx
       mov      rdx, 0x1B99C70B490
       call     [System.ArgumentOutOfRangeException:.ctor(System.String,System.Object,System.String):this]
       mov      rcx, rbx
       call     CORINFO_HELP_THROW
       int3

G_M000_IG180:                ;; offset=0x1D73
       mov      rcx, 0x7FF9E8A096A8
       call     CORINFO_HELP_NEWSFAST
       mov      rsi, rax
       mov      rcx, rsi
       mov      rdx, 0x1B99C70B320
       call     [System.InvalidOperationException:.ctor(System.String):this]
       mov      rcx, rsi
       call     CORINFO_HELP_THROW
       int3

G_M000_IG181:                ;; offset=0x1DA1
       mov      dword ptr [rbp-0x1B0], r13d
       mov      dword ptr [rbp-0x1AC], r12d
       mov      r12d, dword ptr [rbp-0x174]
       mov      dword ptr [rbp-0x1A8], r12d
       lea      rcx, [rbp-0x1B0]
       call     [System.ThrowHelper:ThrowAddingDuplicateWithKeyArgumentException[SpatialLab.Smoke.Site](SpatialLab.Smoke.Site)]
       int3

G_M000_IG182:                ;; offset=0x1DCB
       call     [System.ThrowHelper:ThrowInvalidOperationException_ConcurrentOperationsNotSupported()]
       int3

G_M000_IG183:                ;; offset=0x1DD2
       lea      rcx, [rbp-0x148]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0x148]
       jmp      G_M000_IG88

G_M000_IG184:                ;; offset=0x1DED
       vxorps   ymm0, ymm0, ymm0
       vmovdqu  ymmword ptr [rbp-0xA8], ymm0
       vmovdqu32 xmmword ptr [rbp-0x90], xmm0
       jmp      G_M000_IG109

G_M000_IG185:                ;; offset=0x1E05
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 3
       jbe      G_M000_IG196
       add      rsi, 40
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0x150]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0x150]
       sub      rcx, r13
       jo       G_M000_IG197
       add      rcx, rdi
       jo       G_M000_IG197
       mov      qword ptr [rsi], rcx
       jmp      G_M000_IG110

G_M000_IG186:                ;; offset=0x1E4D
       lea      rcx, [rbp-0x158]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      r13, qword ptr [rbp-0x158]
       jmp      G_M000_IG111

G_M000_IG187:                ;; offset=0x1E68
       mov      ecx, 2
       call     [System.ThrowHelper:ThrowArgumentNullException(int)]
       int3

G_M000_IG188:                ;; offset=0x1E74
       mov      r9d, dword ptr [r10+0x04]
       add      r9d, -24
       shr      r9d, 3
       movsxd   r8, r9d
       mov      r8d, dword ptr [rax+4*r8]
       shl      r9d, 3
       movsxd   r9, r9d
       add      rax, r9
       jmp      G_M000_IG112

G_M000_IG189:                ;; offset=0x1E96
       call     [System.ThrowHelper:ThrowIndexOutOfRangeException()]
       int3

G_M000_IG190:                ;; offset=0x1E9D
       mov      rcx, r8
       call     [System.SpanHelpers:ClearWithoutReferences(byref,nuint)]
       jmp      G_M000_IG113

G_M000_IG191:                ;; offset=0x1EAB
       mov      rdx, r12
       call     [System.Collections.Generic.List`1[System.__Canon]:AddWithResize(System.__Canon):this]
       jmp      G_M000_IG115

G_M000_IG192:                ;; offset=0x1EB9
       mov      rsi, gword ptr [rbx+0x98]
       cmp      dword ptr [rsi+0x08], 2
       jbe      SHORT G_M000_IG196
       add      rsi, 32
       mov      rdi, qword ptr [rsi]
       lea      rcx, [rbp-0x160]
       vzeroupper
       call     Interop+Kernel32:QueryPerformanceCounter(ptr):int
       mov      rcx, qword ptr [rbp-0x160]
       sub      rcx, r13
       jo       SHORT G_M000_IG197
       add      rcx, rdi
       jo       SHORT G_M000_IG197
       mov      qword ptr [rsi], rcx
       jmp      G_M000_IG122

G_M000_IG193:                ;; offset=0x1EF5
       cmp      r15d, 2
       je       G_M000_IG123

G_M000_IG194:                ;; offset=0x1EFF
       mov      rsi, gword ptr [rbx+0x20]
       mov      edi, dword ptr [rsi+0x14]
       xor      r14d, r14d
       jmp      G_M000_IG125

G_M000_IG195:                ;; offset=0x1F0E
       add      r15d, 1
       jo       SHORT G_M000_IG197
       jmp      G_M000_IG87

G_M000_IG196:                ;; offset=0x1F19
       call     CORINFO_HELP_RNGCHKFAIL
       int3

G_M000_IG197:                ;; offset=0x1F1F
       call     CORINFO_HELP_OVERFLOW
       int3

G_M000_IG198:                ;; offset=0x1F25
       sub      rsp, 56

G_M000_IG199:                ;; offset=0x1F29
       cmp      gword ptr [rbp-0x1D0], 0
       je       SHORT G_M000_IG201

G_M000_IG200:                ;; offset=0x1F33
       mov      rcx, gword ptr [rbp-0x1D0]
       mov      r11, 0x7FF9E87E0568
       call     [r11]System.IDisposable:Dispose():this

G_M000_IG201:                ;; offset=0x1F47
       nop

G_M000_IG202:                ;; offset=0x1F48
       vzeroupper
       add      rsp, 56
       ret

; Total bytes of code 8016
