# 1E | Component evidence

## Before correction

The original C branch searches at Change, materializes 64 calls to Word even for one existing exception, packs again, copies the outer array, allocates a dirty array, looks up old length and linearly walks the bucket prefix. Sorting already skips one key. Optional discovery rebuilds even for identical membership and calls Measure for its counter. L2 expands sparse indices directly. In the first parts worker window 2, C decode including patch took 272 ns, dirty array 21 ns, length search 19 ns and outer clone 116 ns. These overlapping probes cannot predict end-to-end savings.

C's resolved checker sample still took 12.5 vs 5.0 ns in that window. Descriptor copy versus reference was 13.9 vs 12.7. Test the dense branch and one-key splice, keeping the parent and full fallback. Bulk speed, copies and descriptor causation remain open.
