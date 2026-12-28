#!/bin/bash
# Breaks the test stream in all supported ways, one after another, and checks after each
# break that the player has reconnected and still plays the web radio element.
# Needs: stream_server.py running, a player with WebRadioTest.ares and its web API.
#   PLAYER=http://localhost:11113 CONTROL=http://localhost:8766 ./run_breaks.sh
PLAYER=${PLAYER:-http://localhost:11113}
CONTROL=${CONTROL:-http://localhost:8766}
ELEMENT=${ELEMENT:-2}
failures=0

active() {
    curl -s "$PLAYER/api/state" | python3 -c "import json,sys; print('yes' if $ELEMENT in json.load(sys.stdin)['activeElements'] else 'no')"
}
connections() {
    curl -s "$CONTROL/status" | sed -n 's/^connections: \([0-9]*\).*/\1/p'
}
# number of the newest open stream connection
newest() {
    curl -s "$CONTROL/status" | sed -n 's/^last: \([0-9]*\).*/\1/p'
}
# remembers the current connection, then prints the step
step() {
    before=$(newest)
    echo "$(date +%T) == $*"
}
# waits up to $1 seconds until the player plays over a new stream connection
expect_playing() {
    local limit=$1 i
    for ((i = 0; i < limit; i++)); do
        if [ "$(connections)" = "1" ] && [ "$(newest)" -gt "${before:-0}" ] && [ "$(active)" = "yes" ]; then
            echo "$(date +%T)    ok: playing again after ${i} s"
            return
        fi
        sleep 1
    done
    echo "$(date +%T)    FAILED: not playing after ${limit} s (active: $(active), connections: $(connections))"
    failures=$((failures + 1))
}

step "start element $ELEMENT"
if [ "$(active)" = "yes" ]; then
    before=0
else
    curl -s -X POST "$PLAYER/api/elements/$ELEMENT/switch" > /dev/null
fi
expect_playing 10

for n in 1 2 3; do
    sleep 25
    step "drop $n (connection closed)"
    curl -s "$CONTROL/drop" > /dev/null
    expect_playing 15
done

sleep 25
step "drop with TCP reset"
curl -s "$CONTROL/drop?rst=1" > /dev/null
expect_playing 15

sleep 25
step "stall (no data, connection stays open)"
curl -s "$CONTROL/stall" > /dev/null
# detected after 10 s without data, then reconnected; the stalled connection is closed by the player
sleep 3
expect_playing 20
curl -s "$CONTROL/resume" > /dev/null

sleep 25
step "refuse connections for 20 s"
curl -s "$CONTROL/refuse?s=20" > /dev/null
sleep 20
expect_playing 30

sleep 25
step "HTTP 503 for 15 s"
curl -s "$CONTROL/error?s=15" > /dev/null
sleep 15
expect_playing 30

sleep 25
step "the next 3 connections break after a second each (delays must grow)"
curl -s "$CONTROL/accept-drop?n=3" > /dev/null
sleep 5
expect_playing 40

sleep 25
step "stop the element while the player waits to reconnect"
curl -s "$CONTROL/refuse?s=15" > /dev/null
sleep 4
curl -s -X POST "$PLAYER/api/elements/$ELEMENT/switch" > /dev/null
# the port accepts again after 11 s; a player that still tried would connect within 45 s
reconnected=no
for ((i = 0; i < 45; i++)); do
    sleep 1
    [ "$(connections)" != "0" ] && reconnected=yes
done
if [ "$(active)" = "no" ] && [ "$reconnected" = "no" ]; then
    echo "$(date +%T)    ok: stopped, no new connection"
else
    echo "$(date +%T)    FAILED: active: $(active), reconnected: $reconnected"
    failures=$((failures + 1))
fi

echo "$failures failure(s); see the server's log for the connections"
exit $failures
