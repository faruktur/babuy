-- Runs once, when the data volume is empty.

-- Read model: one row per vehicle, the position the interface draws on the map.
-- Kept apart from the raw measurements table so the live path reads one row, not a scan.
create table vehicle_last_position (
    vehicle_id       text primary key,
    measurement_time timestamptz not null,
    lat              double precision not null,
    lon              double precision not null,
    speed            double precision not null
);
