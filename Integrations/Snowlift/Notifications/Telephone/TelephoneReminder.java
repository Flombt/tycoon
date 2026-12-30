package com.flo.tycoon.notifications;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.ActivityNotFoundException;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.net.Uri;
import android.os.Build;
import android.os.SystemClock;
import android.provider.Settings;
import android.util.Log;

import org.json.JSONException;
import org.json.JSONObject;

import java.util.UUID;

public final class TelephoneReminder extends BroadcastReceiver {
    private static final String TAG = "SnowliftTelephone";
    private static final String STORE = "snowlift_telephone_rappels";
    private static final String CHANNEL = "tycoon_reminders";
    private static final String PROFILE = "carriere";
    private static final String ARMED = "armed";
    private static final String PENDING = "pending-";
    private static final String POSTED = "posted-";
    private static final String DESTINATION = "destination-";
    private static final String EXPIRES = "expires-";
    private static final String DELIVER = "com.flo.snowlift.telephone.DELIVER";
    private static final String OPEN = "com.flo.snowlift.telephone.OPEN";
    private static final String ID = "reminder-id";
    private static final String TOKEN = "reminder-token";
    private static final int FIRST_ID = 1831;
    private static final int SECOND_ID = 1832;
    private static final long FIRST_DELAY = 60_000L;
    private static final long SECOND_DELAY = 135_000L;
    private static final long WINDOW = 600_000L;
    private static final int IMMUTABLE_ONCE = PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_ONE_SHOT;

    public static boolean canSchedule(Context context) {
        return Build.VERSION.SDK_INT < Build.VERSION_CODES.S
                || context.getSystemService(AlarmManager.class).canScheduleExactAlarms();
    }

    public static void requestExact(Activity activity) {
        if (canSchedule(activity)) return;
        Intent settings = new Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM,
                Uri.fromParts("package", activity.getPackageName(), null));
        try {
            activity.startActivity(settings);
        } catch (ActivityNotFoundException failure) {
            Log.w(TAG, "Exact alarm settings unavailable", failure);
        }
    }

    public static synchronized boolean arm(Context context) {
        if (!TycoonReminder.isEnabled(context) || !canSchedule(context)) return false;
        reset(context);
        return store(context).edit().putBoolean(ARMED, true).commit();
    }

    public static synchronized boolean isArmed(Context context) {
        if (!TycoonReminder.isEnabled(context) || !canSchedule(context)) return false;
        SharedPreferences store = store(context);
        long now = SystemClock.elapsedRealtime();
        return store.getBoolean(ARMED, false)
                || active(store, FIRST_ID, now) || active(store, SECOND_ID, now);
    }

    public static synchronized void reset(Context context) {
        store(context).edit().clear().commit();
        cancel(context, FIRST_ID);
        cancel(context, SECOND_ID);
    }

    public static synchronized boolean schedule(Context context,
                                                String title1, String body1, String dest1,
                                                String title2, String body2, String dest2) {
        SharedPreferences store = store(context);
        if (!store.getBoolean(ARMED, false)) return false;
        if (!TycoonReminder.isEnabled(context) || !canSchedule(context)
                || !validReminder(title1, body1, dest1) || !validReminder(title2, body2, dest2)) {
            reset(context);
            return false;
        }

        String firstToken = UUID.randomUUID().toString();
        String secondToken = UUID.randomUUID().toString();
        long now = SystemClock.elapsedRealtime();
        long firstDue = now + FIRST_DELAY;
        long secondDue = now + SECOND_DELAY;
        // Consume the arm first. If the process dies midway through scheduling, neither token is valid.
        if (!store.edit().remove(ARMED).commit()) {
            reset(context);
            return false;
        }

        try {
            scheduleSlot(context, FIRST_ID, firstToken, firstDue, title1, body1, dest1);
            scheduleSlot(context, SECOND_ID, secondToken, secondDue, title2, body2, dest2);
            if (store.edit().putString(PENDING + FIRST_ID, firstToken)
                    .putLong(EXPIRES + FIRST_ID, firstDue + WINDOW)
                    .putString(PENDING + SECOND_ID, secondToken)
                    .putLong(EXPIRES + SECOND_ID, secondDue + WINDOW)
                    .commit()) return true;
        } catch (RuntimeException failure) {
            // In particular, exact alarm access may be revoked between checking and scheduling.
            Log.w(TAG, "Unable to schedule the pair of test reminders", failure);
        }
        reset(context);
        return false;
    }

    @Override
    public void onReceive(Context context, Intent intent) {
        deliver(context, intent);
    }

    private static synchronized void deliver(Context context, Intent intent) {
        if (intent == null || !DELIVER.equals(intent.getAction())) return;
        int id = intent.getIntExtra(ID, 0);
        if (!validId(id)) return;
        SharedPreferences store = store(context);
        String token = intent.getStringExtra(TOKEN);
        if (!ReminderPolicy.matchesToken(token, store.getString(PENDING + id, null))) return;
        long now = SystemClock.elapsedRealtime();
        long due = intent.getLongExtra("due", 0);
        long remaining = store.getLong(EXPIRES + id, 0) - now;
        String title = intent.getStringExtra("title");
        String body = intent.getStringExtra("body");
        String destination = intent.getStringExtra("destination");
        Intent launch = context.getPackageManager().getLaunchIntentForPackage(context.getPackageName());
        if (due <= 0 || now < due || remaining <= 0 || !TycoonReminder.isEnabled(context)
                || !validReminder(title, body, destination) || launch == null) {
            forgetSlot(store.edit(), id).commit();
            return;
        }

        launch.setAction(OPEN).putExtra(ID, id).putExtra(TOKEN, token)
                .addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        PendingIntent open = PendingIntent.getActivity(context, id, launch,
                IMMUTABLE_ONCE | PendingIntent.FLAG_CANCEL_CURRENT);
        if (!store.edit().remove(PENDING + id).putString(POSTED + id, token)
                .putString(DESTINATION + id, destination).commit()) {
            open.cancel();
            return;
        }
        try {
            post(context, id, remaining, open, title, body);
        } catch (SecurityException failure) {
            Log.w(TAG, "Notification permission unavailable when posting a test reminder", failure);
            forgetSlot(store.edit(), id).commit();
            open.cancel();
        }
    }

    public static synchronized String takeRoute(Activity activity) {
        Intent launch = activity.getIntent();
        if (launch == null || !OPEN.equals(launch.getAction())) return null;
        int id = launch.getIntExtra(ID, 0);
        if (!validId(id)) return null;
        String token = launch.getStringExtra(TOKEN);
        launch.removeExtra(TOKEN);
        SharedPreferences store = store(activity);
        if (!ReminderPolicy.matchesToken(token, store.getString(POSTED + id, null))) return null;
        String destination = store.getString(DESTINATION + id, null);
        long expires = store.getLong(EXPIRES + id, 0);
        if (!forgetSlot(store.edit(), id).commit()
                || !ReminderPolicy.canOpen(SystemClock.elapsedRealtime(), expires, PROFILE, destination,
                TycoonReminder.isEnabled(activity))) return null;
        try {
            return new JSONObject().put("profile", PROFILE).put("destination", destination).toString();
        } catch (JSONException failure) {
            return null;
        }
    }

    private static void post(Context context, int id, long remaining, PendingIntent open,
                             String title, String body) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        Notification.Builder builder;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            if (manager.getNotificationChannel(CHANNEL) == null) {
                NotificationChannel channel = new NotificationChannel(CHANNEL, "Rappels du parc",
                        NotificationManager.IMPORTANCE_LOW);
                channel.setSound(null, null);
                channel.enableVibration(false);
                manager.createNotificationChannel(channel);
            }
            builder = new Notification.Builder(context, CHANNEL).setTimeoutAfter(remaining);
        } else {
            builder = new Notification.Builder(context).setPriority(Notification.PRIORITY_LOW);
        }
        manager.notify(id, builder.setSmallIcon(R.drawable.tycoon_reminder)
                .setContentTitle(title).setContentText(body).setContentIntent(open).setAutoCancel(true).build());
    }

    private static void scheduleSlot(Context context, int id, String token, long due,
                                     String title, String body, String destination) {
        Intent reminder = alarmIntent(context).putExtra(ID, id).putExtra(TOKEN, token)
                .putExtra("due", due).putExtra("title", title).putExtra("body", body)
                .putExtra("destination", destination);
        PendingIntent alarm = PendingIntent.getBroadcast(context, id, reminder,
                IMMUTABLE_ONCE | PendingIntent.FLAG_CANCEL_CURRENT);
        context.getSystemService(AlarmManager.class).setExact(AlarmManager.ELAPSED_REALTIME_WAKEUP, due, alarm);
    }

    private static void cancel(Context context, int id) {
        PendingIntent alarm = PendingIntent.getBroadcast(context, id, alarmIntent(context),
                IMMUTABLE_ONCE | PendingIntent.FLAG_NO_CREATE);
        if (alarm != null) {
            context.getSystemService(AlarmManager.class).cancel(alarm);
            alarm.cancel();
        }
        context.getSystemService(NotificationManager.class).cancel(id);
    }

    private static Intent alarmIntent(Context context) {
        return new Intent(context, TelephoneReminder.class).setAction(DELIVER);
    }

    private static SharedPreferences store(Context context) {
        return context.getSharedPreferences(STORE, Context.MODE_PRIVATE);
    }

    private static SharedPreferences.Editor forgetSlot(SharedPreferences.Editor editor, int id) {
        return editor.remove(PENDING + id).remove(POSTED + id).remove(DESTINATION + id).remove(EXPIRES + id);
    }

    private static boolean active(SharedPreferences store, int id, long now) {
        return now < store.getLong(EXPIRES + id, 0)
                && (store.contains(PENDING + id) || store.contains(POSTED + id));
    }

    private static boolean validId(int id) {
        return id == FIRST_ID || id == SECOND_ID;
    }

    private static boolean validReminder(String title, String body, String destination) {
        return title != null && !title.isEmpty() && body != null
                && ReminderPolicy.hasDestination(PROFILE, destination);
    }
}
