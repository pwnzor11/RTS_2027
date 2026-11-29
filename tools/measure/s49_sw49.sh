# s49 campaign sweep: the 23 new missions + lb_06, tiers 1/3/5, 12 seeds (3 chunks x 4). Copy of s48 sw48b. COMMIT set at submit.
COMMIT=${COMMIT:?}
SRC=/work/src/rts/$COMMIT; CASES=()
for m in lb_06 auth_08 auth_09 auth_10 auth_11 auth_12 dir_07 dir_08 dir_09 dir_10 dir_11 dir_12 lb_07 lb_08 lb_09 lb_10 lb_11 lb_12 exp_07 exp_08 exp_09 exp_10 exp_11 exp_12; do
  for t in 1 3 5; do CASES+=("$m:$t"); done
done
PER=4; CHUNKS=3; C=${CASES[$((IDX / CHUNKS))]}; CH=$((IDX % CHUNKS)); FROM=$((1 + CH * PER))
[ -n "$C" ] || exit 0
for k in $(seq 360); do [ -f $SRC/.built ] && break; sleep 20; done
DLL=$(find $SRC/tests/Scripting.Tests/bin/Release -name '*Scripting.Tests.dll' | head -1)
T0=$(date +%s)
cd /tmp && RTS_SWEEP="$C" RTS_SWEEP_N=$PER RTS_SWEEP_FROM=$FROM RTS_SWEEP_OUT="$OUT/lines.$IDX" \
  dotnet test "$DLL" --filter FullyQualifiedName~SeedSweep --logger "console;verbosity=detailed" > "$OUT/job.$IDX.log" 2>&1 || true
[ -s "$OUT/lines.$IDX" ] || { echo "no SWEEP line for $C from $FROM"; tail -30 "$OUT/job.$IDX.log"; exit 1; }
sed -i "s/^/from $FROM /" "$OUT/lines.$IDX"
echo "$C c$CH $(( $(date +%s) - T0 ))s" >> "$OUT/times.txt"
