#!/bin/sh
set -e

if [ -z "${ConnectionStrings__Database}" ]; then
    echo "ConnectionStrings__Database is not set" >&2
    exit 1
fi

/app/bundles/users --connection "${ConnectionStrings__Database}"
/app/bundles/profiles --connection "${ConnectionStrings__Database}"
/app/bundles/astrology --connection "${ConnectionStrings__Database}"
/app/bundles/matching --connection "${ConnectionStrings__Database}"
/app/bundles/chat --connection "${ConnectionStrings__Database}"
/app/bundles/notifications --connection "${ConnectionStrings__Database}"
